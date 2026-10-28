using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Xunit;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

public sealed class ToolMaintenanceTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private static readonly byte[] Old = [1, 2, 3];
    private static readonly byte[] New = [4, 5, 6];
    private static EngineRelease Release => new("2026.10.26", new("https://github.com/yt-dlp/yt-dlp/releases/download/2026.10.26/yt-dlp.exe"), Convert.ToHexString(SHA256.HashData(New)), New.Length);
    private sealed class Runner(Func<string, ProcessResult> run) : IProcessRunner
    {
        public Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> arguments, Action<string>? onLine, CancellationToken token) { token.ThrowIfCancellationRequested(); return Task.FromResult(run(executable)); }
    }
    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(send(request));
    }
    private static HttpClient BinaryClient(byte[] bytes) => new(new Handler(_ => new(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) }));

    [Fact]
    public async Task OfficialReleaseChecksBothPublishedHashes()
    {
        var release = Release;
        var metadata = JsonSerializer.Serialize(new { tag_name = release.Version, draft = false, prerelease = false, assets = new[] { new { name = "yt-dlp.exe", browser_download_url = release.DownloadUrl.AbsoluteUri, size = release.Size, digest = "sha256:" + release.Sha256.ToLowerInvariant() } } });
        using var client = new HttpClient(new Handler(request => { Assert.Contains(request.RequestUri!.Host == "api.github.com" ? "application/vnd.github+json" : "application/octet-stream", request.Headers.Accept.Select(a => a.MediaType)); return new(HttpStatusCode.OK) { Content = new StringContent(request.RequestUri!.Host == "api.github.com" ? metadata : release.Sha256 + "  yt-dlp.exe\n") }; }));
        Assert.Equal(release.Sha256.ToLowerInvariant(), (await new ToolUpdater(client).CheckAsync(Token)).Sha256);
        using var mismatch = new HttpClient(new Handler(request => new(HttpStatusCode.OK) { Content = new StringContent(request.RequestUri!.Host == "api.github.com" ? metadata : new string('0', 64) + "  yt-dlp.exe\n") }));
        await Assert.ThrowsAsync<IOException>(() => new ToolUpdater(mismatch).CheckAsync(Token));
    }
    [Theory]
    [InlineData("corrupt")] [InlineData("wrongVersion")] [InlineData("postInstall")] [InlineData("network")] [InlineData("cancelled")]
    public async Task FailedUpdatePreservesWorkingExecutable(string failure)
    {
        using var temp = new TempDirectory(); var executable = Path.Combine(temp.Path, "yt-dlp.exe"); await File.WriteAllBytesAsync(executable, Old, Token);
        using var client = failure == "network" ? new HttpClient(new Handler(_ => new(HttpStatusCode.ServiceUnavailable))) : BinaryClient(failure == "corrupt" ? [9, 9, 9] : New);
        var runner = new Runner(path => new(failure == "postInstall" && path == executable ? 1 : 0, failure == "wrongVersion" ? "2026.10.21" : Release.Version, ""));
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Token); if (failure == "cancelled") cancellation.Cancel();
        await Assert.ThrowsAnyAsync<Exception>(() => new ToolUpdater(client, runner).InstallAsync(executable, Release, cancellation.Token));
        Assert.Equal(Old, await File.ReadAllBytesAsync(executable, Token));
        Assert.Empty(Directory.GetFiles(temp.Path, "yt-dlp-update-*"));
    }
    [Fact]
    public async Task VerifiedUpdateCanBeRolledBackButAlteredBackupIsRejected()
    {
        using var temp = new TempDirectory(); var executable = Path.Combine(temp.Path, "yt-dlp.exe"); await File.WriteAllBytesAsync(executable, Old, Token);
        using var client = BinaryClient(New); var updater = new ToolUpdater(client, new Runner(_ => new(0, Release.Version, "")));
        await updater.InstallAsync(executable, Release, Token); Assert.Equal(New, await File.ReadAllBytesAsync(executable, Token)); Assert.True(ToolUpdater.HasRollback(executable));
        await File.WriteAllBytesAsync(executable + ".previous", [99], Token);
        await Assert.ThrowsAsync<IOException>(() => updater.RollbackAsync(executable, Token)); Assert.Equal(New, await File.ReadAllBytesAsync(executable, Token));
        await File.WriteAllBytesAsync(executable + ".previous", Old, Token); await updater.RollbackAsync(executable, Token);
        Assert.Equal(Old, await File.ReadAllBytesAsync(executable, Token)); Assert.False(ToolUpdater.HasRollback(executable));
    }
    [Fact]
    public async Task UntrustedSourceIsRejectedBeforeAnyRequestOrExecution()
    {
        using var temp = new TempDirectory(); using var client = new HttpClient(new Handler(_ => throw new Xunit.Sdk.XunitException("No request expected")));
        await Assert.ThrowsAsync<IOException>(() => new ToolUpdater(client).InstallAsync(Path.Combine(temp.Path, "yt-dlp.exe"), Release with { DownloadUrl = new("https://evil.example/yt-dlp.exe") }, Token));
        Assert.False(ToolUpdater.IsNewer("2026.10.21", "2026.10.26")); Assert.False(ToolUpdater.IsNewer("2026.10.26", "2026.10.26")); Assert.True(ToolUpdater.IsNewer("2026.10.26", "2026.10.21"));
    }
    [Fact]
    public async Task DiagnosticsIdentifyProbeSeparatelyAndRespectCancellation()
    {
        var runner = new Runner(path => path == "ffprobe" ? new(1, "", "failed") : new(0, "version", ""));
        var health = await ToolHealthCheck.CheckAsync(new("yt-dlp", "ffmpeg", "ffprobe", "node"), Token, runner);
        Assert.True(health.Converter); Assert.False(health.Probe); Assert.False(health.Ready); Assert.Equal(4, health.Tools.Count);
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ToolHealthCheck.CheckAsync(new("a", "b", "c", "d"), cancelled.Token, runner));
    }
    [Theory]
    [InlineData("No space left on device HTTP Error 403", DownloadFailureKind.DiskFull)]
    [InlineData("Access denied", DownloadFailureKind.AccessDenied)]
    [InlineData("network timed out", DownloadFailureKind.Network)]
    [InlineData("Sign in to confirm you're not a bot", DownloadFailureKind.Authentication)]
    [InlineData("Sign in to confirm your age", DownloadFailureKind.AgeRestricted)]
    [InlineData("HTTP Error 429", DownloadFailureKind.RateLimited)]
    [InlineData("HTTP Error 403", DownloadFailureKind.Forbidden)]
    public void ErrorsOfferSpecificRecovery(string message, DownloadFailureKind kind) => Assert.Equal(kind, DownloadErrors.Classify(message).Kind);
    [Fact]
    public void DiagnosticOmitsSignedUrlsAndAccessInformation()
    {
        var text = DownloadErrors.Sanitize("ERROR https://example.com/media?sig=secret\nCookie: secret\nAuthorization: token\n" + Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        Assert.DoesNotContain("secret", text); Assert.DoesNotContain("https://", text); Assert.DoesNotContain(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), text);
        Assert.Equal(DownloadFailureKind.DiskFull, DownloadErrors.FromException(new IOException("Mensagem localizada", unchecked((int)0x80070070))).Kind);
    }
}
