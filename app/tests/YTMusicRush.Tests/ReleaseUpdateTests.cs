using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

public sealed class ReleaseUpdateTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> send) : HttpMessageHandler { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) { cancellationToken.ThrowIfCancellationRequested(); return Task.FromResult(send(request)); } }
    private static readonly byte[] Binary = Encoding.UTF8.GetBytes("MZ verified test installer");
    private static object Asset(string name, long id, byte[] content, string tag = "v1.3.7") => new { name, id, url = $"https://api.github.com/repos/HeliumMarcos/YTMusicRush/releases/assets/{id}", browser_download_url = $"https://github.com/HeliumMarcos/YTMusicRush/releases/download/{tag}/{name}", size = content.LongLength, digest = "sha256:" + Hash(content) };
    [Theory]
    [InlineData("valid")] [InlineData("badSums")] [InlineData("prerelease")] [InlineData("truncated")] [InlineData("altered")]
    public async Task AppReleaseValidatesStableAssetsChecksumsAndFinalFile(string scenario)
    {
        using var temp = new TempDirectory(); var name = "YTMusicRush-1.3.7-win-x64-Setup.exe"; var sums = Encoding.UTF8.GetBytes((scenario == "badSums" ? new string('0', 64) : Hash(Binary)) + "  " + name + "\n");
        var metadata = JsonSerializer.SerializeToUtf8Bytes(new { tag_name = "v1.3.7", draft = false, prerelease = scenario == "prerelease", assets = new[] { Asset(name, 1, Binary), Asset("SHA256SUMS.txt", 2, sums) } });
        using var client = new HttpClient(new Handler(r =>
        {
            Assert.Null(r.Headers.Authorization);
            var uri = r.RequestUri!;
            var data = uri.AbsoluteUri switch
            {
                "https://api.github.com/repos/HeliumMarcos/YTMusicRush/releases/latest" => metadata,
                "https://github.com/HeliumMarcos/YTMusicRush/releases/download/v1.3.7/SHA256SUMS.txt" => sums,
                "https://github.com/HeliumMarcos/YTMusicRush/releases/download/v1.3.7/YTMusicRush-1.3.7-win-x64-Setup.exe" => scenario switch
                {
                    "truncated" => Binary[..5],
                    "altered" => Binary.Select(b => (byte)(b ^ 1)).ToArray(),
                    _ => Binary
                },
                _ => throw new InvalidOperationException($"Unexpected URL: {uri}")
            };
            return new(HttpStatusCode.OK) { Content = new ByteArrayContent(data) };
        }));
        var updater = new AppReleaseUpdater(new(client, _ => throw new InvalidOperationException("A consulta pública não deve buscar credenciais.")));
        if (scenario is "badSums" or "prerelease") { await Assert.ThrowsAsync<IOException>(() => updater.CheckAsync(Token)); return; }
        var release = await updater.CheckAsync(Token); var path = Path.Combine(temp.Path, release.Name);
        if (scenario is "truncated" or "altered") { await Assert.ThrowsAsync<IOException>(() => updater.DownloadAsync(release, path, null, Token)); Assert.False(File.Exists(path)); Assert.False(File.Exists(path + ".partial")); return; }
        await updater.DownloadAsync(release, path, null, Token); using (AppReleaseUpdater.OpenVerifiedInstaller(path, release)) { Assert.Throws<IOException>(() => File.WriteAllText(path, "locked")); }
        await File.WriteAllTextAsync(path, "changed", Token); Assert.Throws<IOException>(() => AppReleaseUpdater.OpenVerifiedInstaller(path, release));
    }
    [Fact]
    public async Task RedirectNeverSendsCredentialsToAssetHostAndRejectsUntrustedHosts()
    {
        var requests = new List<(string Host, bool Auth)>(); var credentialCalls = 0;
        using var client = new HttpClient(new Handler(request =>
        {
            requests.Add((request.RequestUri!.Host, request.Headers.Authorization is not null));
            if (request.RequestUri.Host != "api.github.com") return new(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2]) };
            return request.Headers.Authorization is null ? new(HttpStatusCode.TooManyRequests) : new(HttpStatusCode.Redirect) { Headers = { Location = new("https://release-assets.githubusercontent.com/download") } };
        }));
        var transport = new ReleaseTransport(client, _ => { credentialCalls++; return Task.FromResult<string?>("test-private-value"); });
        Assert.Equal(new byte[] { 1, 2 }, await transport.ReadAsync(new("https://api.github.com/repos/test/releases/latest"), true, 10, Token));
        Assert.Equal(new[] { ("api.github.com", false), ("api.github.com", true), ("release-assets.githubusercontent.com", false) }, requests); Assert.Equal(1, credentialCalls);
        using var badClient = new HttpClient(new Handler(_ => new(HttpStatusCode.Redirect) { Headers = { Location = new("https://evil.example/payload") } }));
        await Assert.ThrowsAsync<IOException>(() => new ReleaseTransport(badClient).ReadAsync(new("https://api.github.com/test"), false, 10, Token));
    }
    [Theory]
    [InlineData(401)] [InlineData(403)] [InlineData(404)]
    public async Task AuthenticationErrorsAreActionableAndDoNotContainSecrets(int status)
    {
        using var client = new HttpClient(new Handler(_ => new((HttpStatusCode)status) { Content = new StringContent("secret-from-server") }));
        var error = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => new ReleaseTransport(client).ReadAsync(new("https://api.github.com/test"), true, 50, Token)); Assert.Contains("GitHub", error.Message); Assert.DoesNotContain("secret", error.Message);
    }
    [Fact]
    public async Task CredentialIsProtectedAndCanBeRemovedWithoutTouchingPreferences()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var temp = new TempDirectory(); var credential = new GitHubCredentials(temp.Path); const string secret = "example-private-test-value-12345";
        await credential.StoreAsync(secret, Token); Assert.True(credential.HasStoredToken); Assert.DoesNotContain(secret, Encoding.UTF8.GetString(await File.ReadAllBytesAsync(Path.Combine(temp.Path, "github-access.bin"), Token)));
        Assert.Equal(secret, await credential.GetAsync(false, Token)); credential.Clear(); Assert.Null(await credential.GetAsync(false, Token));
    }
    [Fact]
    public async Task DesktopControlAcceptsOnlyShowAndShutdownOnCurrentUserPipe()
    {
        var actions = new List<string>(); var pipe = "YTMusicRush.Test." + Guid.NewGuid().ToString("N"); await using var server = new DesktopControl(a => { actions.Add(a); return Task.CompletedTask; }, pipe); server.Start();
        Assert.False(await DesktopControl.SendAsync("execute", pipe, Token)); Assert.True(await DesktopControl.SendAsync("show", pipe, Token)); Assert.True(await DesktopControl.SendAsync("shutdown", pipe, Token));
        for (var i = 0; i < 50 && actions.Count < 2; i++) await Task.Delay(10, Token); Assert.Equal(new[] { "show", "shutdown" }, actions);
    }
}
