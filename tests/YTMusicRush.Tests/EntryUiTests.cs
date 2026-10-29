using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;
using YTMusicRush.App;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

[Collection("Avalonia UI")]
public sealed class EntryUiTests
{
    [AvaloniaFact]
    public async Task EnterValidatesEntryAndShiftEnterAddsAnotherLine()
    {
        using var temp = new TempDirectory(); await using var vm = new MainViewModel(); await Initialize(vm, temp.Path, new Metadata());
        var window = new MainWindow(vm, false); window.Show(); Render(); var input = window.FindControl<TextBox>("UrlBox")!; input.Focus(); vm.Url = "invalid"; Render();
        window.KeyPress(Avalonia.Input.Key.Enter, Avalonia.Input.RawInputModifiers.None, Avalonia.Input.PhysicalKey.None, null); window.KeyRelease(Avalonia.Input.Key.Enter, Avalonia.Input.RawInputModifiers.None, Avalonia.Input.PhysicalKey.None, null); Render();
        Assert.True(vm.HasInputError); Assert.DoesNotContain('\n', vm.Url); Assert.True(window.FindControl<TextBlock>("InputErrorText")!.IsFocused);
        window.KeyPress(Avalonia.Input.Key.L, Avalonia.Input.RawInputModifiers.Control, Avalonia.Input.PhysicalKey.None, null); window.KeyRelease(Avalonia.Input.Key.L, Avalonia.Input.RawInputModifiers.Control, Avalonia.Input.PhysicalKey.None, null); Render(); Assert.True(input.IsFocused);
        window.KeyPress(Avalonia.Input.Key.Enter, Avalonia.Input.RawInputModifiers.Shift, Avalonia.Input.PhysicalKey.None, null); window.KeyRelease(Avalonia.Input.Key.Enter, Avalonia.Input.RawInputModifiers.Shift, Avalonia.Input.PhysicalKey.None, null); Render();
        Assert.Contains('\n', vm.Url);
        vm.Url = Url(1); Render(); window.KeyPress(Avalonia.Input.Key.Enter, Avalonia.Input.RawInputModifiers.None, Avalonia.Input.PhysicalKey.None, null); window.KeyRelease(Avalonia.Input.Key.Enter, Avalonia.Input.RawInputModifiers.None, Avalonia.Input.PhysicalKey.None, null); Render();
        Assert.Single(vm.Jobs); Assert.Empty(vm.Url); window.Close();
    }
    [AvaloniaFact]
    public async Task ControlVPasteUsesAutoDownloadPreference()
    {
        using var temp = new TempDirectory(); await using var vm = new MainViewModel(); await Initialize(vm, temp.Path, new Metadata()); vm.Settings.AutoPaste = true;
        var window = new MainWindow(vm, false); window.Show(); Render(); window.FindControl<TextBox>("UrlBox")!.Focus(); await window.Clipboard!.SetTextAsync(Url(1));
        window.KeyPress(Avalonia.Input.Key.V, Avalonia.Input.RawInputModifiers.Control, Avalonia.Input.PhysicalKey.None, null); window.KeyRelease(Avalonia.Input.Key.V, Avalonia.Input.RawInputModifiers.Control, Avalonia.Input.PhysicalKey.None, null);
        for (var i = 0; i < 100 && vm.Jobs.Count == 0; i++) { await Task.Delay(5, TestContext.Current.CancellationToken); Render(); }
        Assert.Single(vm.Jobs); Assert.Empty(vm.Url); window.Close();
    }
    private static string Url(int i) => "https://www.youtube.com/watch?v=" + i.ToString("D11");
    private static void Render() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private sealed class Health : IProcessRunner { public Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> args, Action<string>? line, CancellationToken token) => Task.FromResult(new ProcessResult(0, "2026.10.26", "")); }
    private sealed class Metadata : IProcessRunner
    {
        public int Downloads;
        public async Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> args, Action<string>? line, CancellationToken token)
        {
            if (args.Contains("--dump-single-json")) return new(0, args.Contains("--flat-playlist") ? "{\"title\":\"Playlist de teste\",\"entries\":[{\"id\":\"00000000001\",\"title\":\"Uma música\"},{\"id\":\"00000000002\",\"title\":\"Outra música\"},{\"id\":\"00000000003\",\"title\":\"[Private video]\"}]}" : "{\"id\":\"00000000001\",\"title\":\"Uma música\",\"channel\":\"Artista\",\"duration\":120}", "");
            Interlocked.Increment(ref Downloads); await Task.Delay(Timeout.Infinite, token); return new(0, "", "");
        }
    }
    private static async Task Initialize(MainViewModel vm, string directory, IProcessRunner runner)
    {
        var tools = Path.Combine(directory, "tools"); Directory.CreateDirectory(tools);
        foreach (var file in new[] { "yt-dlp.exe", "ffmpeg.exe", "ffprobe.exe", "node.exe" }) await File.WriteAllTextAsync(Path.Combine(tools, file), "fixture", TestContext.Current.CancellationToken);
        await new LibraryStore(Path.Combine(directory, "profile")).SaveAsync(new() { Settings = new() { Destination = Path.Combine(directory, "music"), AutoPaste = false } }, TestContext.Current.CancellationToken);
        await vm.InitializeAsync(tools, Path.Combine(directory, "profile"), null, runner, new Health()); Assert.True(vm.IsReady);
    }
    private sealed class Delayed : IProcessRunner
    {
        public List<TaskCompletionSource<ProcessResult>> Requests { get; } = [];
        public Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> args, Action<string>? line, CancellationToken token) { var tcs = new TaskCompletionSource<ProcessResult>(TaskCreationOptions.RunContinuationsAsynchronously); Requests.Add(tcs); return tcs.Task; }
    }
    [AvaloniaFact]
    public async Task ReplacedAndCancelledLinksNeverDisplayOldPreviewAndDisableDownloadDuringAnalysis()
    {
        using var temp = new TempDirectory(); await using var vm = new MainViewModel(); var runner = new Delayed(); await Initialize(vm, temp.Path, runner);
        var window = new MainWindow(vm, false); window.Show(); vm.Url = Url(1); var first = vm.InspectEntryAsync(false); Render();
        Assert.True(vm.IsAnalyzing); Assert.False(window.FindControl<Button>("DownloadButton")!.IsEffectivelyEnabled); Assert.Equal("Analisando link…", vm.DownloadLabel);
        vm.Url = Url(2); var second = vm.InspectEntryAsync(false); runner.Requests[0].SetResult(new(0, "{\"id\":\"00000000001\",\"title\":\"Old\"}", "")); await first;
        for (var i = 0; i < 100 && runner.Requests.Count < 2; i++) { await Task.Delay(5, TestContext.Current.CancellationToken); Render(); }
        Assert.False(vm.HasEntryReview); runner.Requests[1].SetResult(new(0, "{\"id\":\"00000000002\",\"title\":\"New\"}", "")); await second;
        Assert.Equal("New", vm.ReviewTitle); Assert.True(vm.CanEnqueueReview);
        vm.Url = Url(3); var third = vm.InspectEntryAsync(false); vm.CancelAnalysisCommand.Execute(null); runner.Requests[2].SetResult(new(0, "{\"id\":\"00000000003\",\"title\":\"Cancelled\"}", "")); await third;
        Assert.False(vm.IsAnalyzing); Assert.False(vm.HasEntryReview); window.Close();
    }
    [AvaloniaTheory]
    [InlineData(640, true)] [InlineData(1220, false)]
    public async Task PlaylistSelectionIsExplicitAndOnlyChosenAvailableTracksAreEnqueued(int width, bool light)
    {
        using var temp = new TempDirectory(); await using var vm = new MainViewModel(); var runner = new Metadata(); await Initialize(vm, temp.Path, runner);
        var window = new MainWindow(vm, false) { Width = width, Height = 960, RequestedThemeVariant = light ? ThemeVariant.Light : ThemeVariant.Dark }; window.Show();
        vm.Url = "https://www.youtube.com/playlist?list=PL111111111111"; await vm.SubmitAsync(); Render();
        Assert.True(vm.IsPlaylistReview); Assert.Equal(3, vm.EntryChoices.Count); Assert.Empty(vm.Jobs); Assert.Equal(0, runner.Downloads);
        Assert.True(vm.EnqueueReviewCommand.CanExecute(null)); Assert.True(vm.DownloadCommand.CanExecute(null)); Assert.Equal("Baixar seleção", vm.DownloadLabel);
        Assert.False(vm.EntryChoices[2].Available); vm.EntryChoices[2].Selected = true; Assert.False(vm.EntryChoices[2].Selected);
        vm.EntryChoices[1].Selected = false; Assert.Contains("1 selecionada", vm.ReviewHint);
        var review = window.FindControl<Border>("EntryReviewCard")!; review.BringIntoView(); Render();
        Assert.True(window.FindControl<ScrollViewer>("MainScroll")!.Extent.Width <= window.FindControl<ScrollViewer>("MainScroll")!.Viewport.Width + 1);
        if (Environment.GetEnvironmentVariable("YTMUSICRUSH_VISUAL_DIR") is { } directory) { Directory.CreateDirectory(directory); using var image = window.CaptureRenderedFrame(); image!.Save(Path.Combine(directory, $"playlist-{width}-{light}.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default); }
        vm.EnqueueReviewCommand.Execute(null); Assert.Single(vm.Jobs); Assert.Contains("Playlist de teste", vm.Jobs[0].Destination); Assert.Equal("PL111111111111", vm.Jobs[0].PlaylistId); Assert.Contains("1 indisponível", vm.Toast); Assert.Contains("1 faixa(s) não selecionada", vm.Toast);
        Assert.False(vm.HasEntryReview); window.Close();
    }
    [AvaloniaFact]
    public async Task PastedBatchRetainsExactCountsAndDefaultsRemainFast()
    {
        using var temp = new TempDirectory(); await using var vm = new MainViewModel(); await Initialize(vm, temp.Path, new Metadata());
        await vm.ChangeQuickPreferencesAsync(s => s.AutoPaste = true);
        await vm.PasteAsync(Url(1) + "\n" + Url(2) + "\n" + Url(1) + "\ninvalid\nhttps://youtube.com/playlist?list=PL111111111111");
        Assert.Equal(2, vm.Jobs.Count); Assert.Contains("2 música(s) adicionada", vm.Toast); Assert.Contains("1 já está", vm.Toast); Assert.Contains("1 link(s) inválido", vm.Toast); Assert.Contains("1 playlist(s) ignorada", vm.Toast);
        Assert.True(vm.Settings.BestQuality); Assert.False(vm.HasEntryReview); Assert.Empty(vm.Url);
    }
    [AvaloniaFact]
    public async Task QuickPreferencesProfilesAndRootPersistWithoutChangingExistingJobs()
    {
        using var temp = new TempDirectory(); await using var vm = new MainViewModel(); await Initialize(vm, temp.Path, new Metadata());
        vm.Url = Url(1); await vm.SubmitAsync(); var originalDestination = vm.Jobs[0].Destination;
        await vm.ChangeQuickPreferencesAsync(s => { s.BestQuality = false; s.Quality = 256; s.Destination = Path.Combine(temp.Path, "new-root"); s.Profiles.Add(new() { Name = "Perfil", Destination = s.Destination, BestQuality = false, Quality = 256 }); });
        Assert.Equal(originalDestination, vm.Jobs[0].Destination); Assert.Equal("256", vm.QuickQuality.Key); Assert.Single(vm.QuickProfiles);
        var window = new MainWindow(vm, false); window.Show(); Render(); var quick = window.FindControl<Button>("QuickPreferencesButton")!;
        quick.Flyout!.ShowAt(quick); Render(); var content = Assert.IsType<StackPanel>(Assert.IsType<Avalonia.Controls.Flyout>(quick.Flyout).Content);
        var quality = content.GetVisualDescendants().OfType<ComboBox>().Single(c => c.Name == "QuickQualityBox"); Assert.Equal(vm.QuickQuality, quality.SelectedItem);
        var presenter = content.GetVisualAncestors().OfType<FlyoutPresenter>().Single();
        Assert.True(window.TryFindResource("Surface", window.ActualThemeVariant, out var surface)); Assert.Equal(Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(surface).Color, Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(presenter.Background).Color); quick.Flyout.Hide();
        Assert.True(window.FindControl<Border>("DropCard")!.Bounds.Height <= 192); window.Close(); await vm.DisposeAsync();
        var saved = await new LibraryStore(Path.Combine(temp.Path, "profile")).LoadAsync(TestContext.Current.CancellationToken); Assert.Equal(256, saved.Settings.Quality); Assert.Single(saved.Settings.Profiles); Assert.Equal(originalDestination, Assert.Single(saved.Jobs).Destination);
    }
}
