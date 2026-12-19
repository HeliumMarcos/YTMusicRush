using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Xunit;
using YTMusicRush.App;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

[Collection("Avalonia UI")]
public sealed class AppHandoffTests
{
    private sealed class Handler(Func<HttpRequestMessage, byte[]> bytes) : HttpMessageHandler { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes(request)) }); }
    private sealed class Running : IProcessRunner
    {
        public async Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> args, Action<string>? line, CancellationToken token) { await Task.Delay(Timeout.Infinite, token); return new(0, "", ""); }
    }
    [AvaloniaTheory]
    [InlineData(false)] [InlineData(true)]
    public async Task InstallerRunsOnlyAfterHashValidationAndDurablePause(bool corrupt)
    {
        using var temp = new TempDirectory(); var profile = Path.Combine(temp.Path, "profile"); var job = new DownloadJob { Url = "https://youtu.be/00000000001", Destination = temp.Path, Status = JobStatus.Paused };
        await new LibraryStore(profile).SaveAsync(new() { Jobs = [job], Settings = new() { Destination = temp.Path, UseGitHubCli = false } }, TestContext.Current.CancellationToken);
        var binary = Encoding.UTF8.GetBytes("MZ test-installer"); string Hash(byte[] b) => Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant(); var name = "YTMusicRush-99.0.0-win-x64-Setup.exe"; var sums = Encoding.UTF8.GetBytes(Hash(binary) + "  " + name + "\n");
        object Asset(string n, int id, byte[] content) => new { name = n, id, size = content.Length, digest = "sha256:" + Hash(content), url = $"https://api.github.com/repos/HeliumMarcos/YTMusicRush/releases/assets/{id}", browser_download_url = $"https://github.com/HeliumMarcos/YTMusicRush/releases/download/v99.0.0/{n}" };
        var metadata = JsonSerializer.SerializeToUtf8Bytes(new { tag_name = "v99.0.0", draft = false, prerelease = false, assets = new[] { Asset(name, 1, binary), Asset("SHA256SUMS.txt", 2, sums) } });
        using var client = new HttpClient(new Handler(r => r.RequestUri!.AbsolutePath.EndsWith("latest") ? metadata : r.RequestUri.AbsolutePath.EndsWith("/SHA256SUMS.txt") ? sums : corrupt ? Encoding.UTF8.GetBytes("corrupt") : binary));
        var launches = 0; var handoffSeen = false;
        await using var vm = new MainViewModel(client, path => { launches++; Assert.True(File.Exists(path)); var saved = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(Path.Combine(profile, "library.json"))); Assert.Equal("paused", saved.GetProperty("pendingJobs")[0].GetProperty("status").GetString()); return true; });
        await vm.InitializeAsync(Path.Combine(temp.Path, "tools"), profile, null, new Running()); vm.InstallerStarted += () => handoffSeen = true;
        vm.Control(vm.Jobs[0]); Dispatcher.UIThread.RunJobs(); await vm.CheckAppUpdateAsync(TestContext.Current.CancellationToken); Assert.True(vm.HasAppUpdate);
        if (corrupt) { await Assert.ThrowsAsync<IOException>(() => vm.InstallAppUpdateAsync(TestContext.Current.CancellationToken)); Assert.Equal(0, launches); Assert.False(handoffSeen); }
        else { await vm.InstallAppUpdateAsync(TestContext.Current.CancellationToken); Assert.Equal(1, launches); Assert.True(handoffSeen); Assert.Equal(JobStatus.Paused, Assert.Single(vm.Jobs).Status); Assert.False(vm.IsReady); }
    }
    [AvaloniaFact]
    public async Task MalformedReleaseHasVisibleErrorAndReenablesChecking()
    {
        using var client = new HttpClient(new Handler(_ => Encoding.UTF8.GetBytes("{}")));
        await using var vm = new MainViewModel(client); vm.CheckAppUpdateCommand.Execute(null);
        for (var i = 0; i < 100 && vm.IsUpdateBusy; i++) { await Task.Delay(10, TestContext.Current.CancellationToken); Dispatcher.UIThread.RunJobs(); }
        Assert.False(vm.IsUpdateBusy); Assert.Contains("Não foi possível", vm.AppUpdateMessage); Assert.True(vm.CheckAppUpdateCommand.CanExecute(null)); Assert.False(vm.CanInstallApp);
    }
}
