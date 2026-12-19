using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.Styling;
using Avalonia.VisualTree;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;
using YTMusicRush.App;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

[Collection("Avalonia UI")]
public sealed class UpdateUiTests
{
    private static void Render() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private static async Task Until(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++) { await Task.Delay(5, TestContext.Current.CancellationToken); Render(); }
        Assert.True(condition()); Render();
    }
    private sealed class Health : IProcessRunner
    {
        public Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> arguments, Action<string>? output, CancellationToken token) => Task.FromResult(new ProcessResult(0, "2026.10.26", ""));
    }
    private sealed class ControlledStream(byte[] content) : Stream
    {
        public TaskCompletionSource Begin { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Next { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private bool _sent;
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken token = default)
        {
            if (_sent) { await Next.Task.WaitAsync(token); throw new IOException("Fixture: rede interrompida."); }
            await Begin.Task.WaitAsync(token); content.AsSpan(0, 1024).CopyTo(buffer.Span); _sent = true; return 1024;
        }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => content.Length;
        public override long Position { get => 0; set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
    private sealed class ReleaseHandler : HttpMessageHandler
    {
        private readonly byte[] _binary = new byte[4096];
        public ControlledStream? Download;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            _binary[0] = (byte)'M'; _binary[1] = (byte)'Z';
            const string name = "YTMusicRush-99.0.0-win-x64-Setup.exe";
            static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            var sums = Encoding.UTF8.GetBytes(Hash(_binary) + "  " + name + "\n");
            object Asset(string n, int id, byte[] bytes) => new { name = n, id, size = bytes.Length, digest = "sha256:" + Hash(bytes), url = $"https://api.github.com/repos/HeliumMarcos/YTMusicRush/releases/assets/{id}", browser_download_url = $"https://github.com/HeliumMarcos/YTMusicRush/releases/download/v99.0.0/{n}" };
            var metadata = JsonSerializer.SerializeToUtf8Bytes(new { tag_name = "v99.0.0", draft = false, prerelease = false, assets = new[] { Asset(name, 1, _binary), Asset("SHA256SUMS.txt", 2, sums) } });
            HttpContent content;
            if (request.RequestUri!.AbsolutePath.EndsWith(name)) { Download = new(_binary); content = new StreamContent(Download); content.Headers.ContentLength = _binary.Length; }
            else content = new ByteArrayContent(request.RequestUri.AbsolutePath.EndsWith("latest") ? metadata : sums);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }
    [AvaloniaTheory]
    [InlineData(640, false, false)] [InlineData(1220, true, true)] [InlineData(640, true, true)] [InlineData(1220, false, false)]
    public async Task BannerShowsRealProgressSharedWithSettingsAndRecoversAfterCancellationOrNetworkFailure(int width, bool light, bool networkFailure)
    {
        using var temp = new TempDirectory(); var handler = new ReleaseHandler(); using var client = new HttpClient(handler); var launches = 0;
        await using var vm = new MainViewModel(client, _ => { launches++; return false; });
        var tools = Path.Combine(temp.Path, "tools"); var profile = Path.Combine(temp.Path, "profile"); Directory.CreateDirectory(tools);
        foreach (var file in new[] { "yt-dlp.exe", "ffmpeg.exe", "ffprobe.exe", "node.exe" }) await File.WriteAllTextAsync(Path.Combine(tools, file), "fixture", TestContext.Current.CancellationToken);
        await new LibraryStore(profile).SaveAsync(new() { Settings = new() { Destination = Path.Combine(temp.Path, "music"), UseGitHubCli = false } }, TestContext.Current.CancellationToken);
        await vm.InitializeAsync(tools, profile, null, new Health(), new Health());
        var window = new MainWindow(vm, false) { Width = width, Height = 960, RequestedThemeVariant = light ? ThemeVariant.Light : ThemeVariant.Dark }; window.Show(); Render();
        await vm.CheckAppUpdateAsync(TestContext.Current.CancellationToken); Render(); Assert.True(vm.HasAppUpdate);
        vm.InstallAppUpdateCommand.Execute(null); await Until(() => handler.Download is not null);
        var banner = window.FindControl<Border>("AppUpdateBanner")!; var progress = window.FindControl<ProgressBar>("BannerUpdateProgress")!; var cancel = window.FindControl<Button>("BannerCancelUpdate")!;
        Assert.True(banner.IsEffectivelyVisible); Assert.True(progress.IsEffectivelyVisible); Assert.True(progress.IsIndeterminate); Assert.True(cancel.IsEffectivelyEnabled); Assert.False(vm.LaterUpdateCommand.CanExecute(null)); Assert.False(vm.CanInstallApp);
        handler.Download!.Begin.SetResult(); await Until(() => vm.UpdateProgress == 25);
        Assert.False(progress.IsIndeterminate); Assert.Equal(25, progress.Value); Assert.Equal("25%", window.FindControl<TextBlock>("BannerUpdatePercent")!.Text);
        await Until(() => progress.GetVisualDescendants().OfType<Panel>().Single(p => p.Name == "IndeterminateRoot").Opacity < 0.01);
        Assert.Equal(0.25, progress.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_Indicator").Bounds.Width / progress.Bounds.Width, 2);
        Assert.Equal(0, launches); Assert.True(window.FindControl<Border>("DropCard")!.Bounds.Height <= (width < 800 ? 270 : 192));
        var scroll = window.FindControl<ScrollViewer>("MainScroll")!; Assert.True(scroll.Extent.Width <= scroll.Viewport.Width + 1);
        if (Environment.GetEnvironmentVariable("YTMUSICRUSH_VISUAL_DIR") is { } directory) { Directory.CreateDirectory(directory); using var image = window.CaptureRenderedFrame(); image!.Save(Path.Combine(directory, $"update-banner-{width}-{light}.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default); }
        vm.OpenSettings(); Render(); window.FindControl<StackPanel>("AppUpdatesSection")!.BringIntoView(); Render();
        Assert.Equal(progress.Value, window.FindControl<ProgressBar>("SettingsUpdateProgress")!.Value); Assert.Equal(progress.IsIndeterminate, window.FindControl<ProgressBar>("SettingsUpdateProgress")!.IsIndeterminate);
        vm.IsSettingsOpen = false; Render(); Assert.True(progress.IsEffectivelyVisible);
        if (networkFailure) handler.Download.Next.SetResult(); else cancel.Command!.Execute(null);
        await Until(() => !vm.IsUpdateBusy);
        Assert.True(vm.HasAppUpdate); Assert.False(vm.IsAppUpdateBusy); Assert.False(progress.IsEffectivelyVisible); Assert.False(cancel.IsEffectivelyVisible); Assert.True(vm.CanInstallApp); Assert.True(vm.LaterUpdateCommand.CanExecute(null));
        Assert.Contains(networkFailure ? "Não foi possível" : "cancelada", vm.AppUpdateMessage); Assert.Equal(0, launches); Assert.False(File.Exists(Path.Combine(profile, "updates", "YTMusicRush-99.0.0-win-x64-Setup.exe.partial")));
        vm.InstallAppUpdateCommand.Execute(null); Assert.True(vm.IsUpdateIndeterminate); Assert.Equal(0, vm.UpdateProgress); vm.CancelUpdateCommand.Execute(null); await Until(() => !vm.IsUpdateBusy); Assert.Equal(0, launches); window.Close();
    }
    [AvaloniaTheory]
    [InlineData(false)] [InlineData(true)]
    public async Task NormalStartupShowsWindowAndExplicitBackgroundHidesOnlyOnInitialOpen(bool startInBackground)
    {
        await using var vm = new MainViewModel(); var window = new MainWindow(vm, false, startInBackground); window.Show(); Dispatcher.UIThread.RunJobs();
        Assert.Equal(!startInBackground, window.IsVisible); Assert.Equal(!startInBackground, window.ShowInTaskbar);
        window.Show(); Dispatcher.UIThread.RunJobs(); Assert.True(window.IsVisible); window.Close();
    }
    [AvaloniaTheory]
    [InlineData(640, false)] [InlineData(1220, false)] [InlineData(640, true)] [InlineData(1220, true)]
    public async Task UpdateSettingsStayWithinWindowAndDoNotExpandMainCard(int width, bool light)
    {
        await using var vm = new MainViewModel(); var window = new MainWindow(vm, false) { Width = width, Height = 960 }; window.Show(); Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        window.RequestedThemeVariant = light ? ThemeVariant.Light : ThemeVariant.Dark;
        Assert.False(vm.CanInstallApp); Assert.False(vm.CanInstallMedia); Assert.False(vm.CanRollbackMedia); Assert.False(window.FindControl<Border>("AppUpdateBanner")!.IsEffectivelyVisible);
        Assert.True(window.FindControl<Border>("DropCard")!.Bounds.Height <= (width < 800 ? 270 : 192));
        vm.OpenSettings(); Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); window.FindControl<StackPanel>("AppUpdatesSection")!.BringIntoView(); Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Assert.True(window.FindControl<Border>("SettingsPanel")!.Bounds.Width <= width); Assert.Equal('●', window.FindControl<TextBox>("GitHubAccessBox")!.PasswordChar);
        var expander = window.FindControl<Expander>("GitHubAccessExpander")!;
        var header = expander.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "ToggleButtonBackground");
        Assert.True(window.TryFindResource("ActionSurface", window.ActualThemeVariant, out var background));
        Assert.Equal(Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(background).Color, Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(header.Background).Color);
        var content = expander.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "ExpanderContent");
        Assert.False(expander.IsExpanded); Assert.False(content.IsVisible);
        if (Environment.GetEnvironmentVariable("YTMUSICRUSH_VISUAL_DIR") is { } directory) { Directory.CreateDirectory(directory); using var image = window.CaptureRenderedFrame(); image!.Save(Path.Combine(directory, $"updates-{width}-{(light ? "light" : "dark")}.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default); }
        expander.IsExpanded = true; Render(); Assert.True(content.IsVisible);
        vm.UseGitHubCli = false; vm.AutoCheckUpdates = false; await vm.SaveSettingsAsync(); Assert.False(vm.Settings.UseGitHubCli); Assert.False(vm.Settings.CheckAppUpdates); window.Close();
    }
}
