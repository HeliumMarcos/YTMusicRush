using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;
using YTMusicRush.App;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

[Collection("Avalonia UI")]
public sealed class AudioUiTests
{
    private static void Render() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    [AvaloniaTheory]
    [InlineData(640, true)] [InlineData(1220, false)]
    public async Task AudioOptionsPersistWithoutChangingOldTasksAndKeepCompactLayout(int width, bool light)
    {
        using var temp = new TempDirectory(); var profile = Path.Combine(temp.Path, "profile"); var old = new DownloadJob { Url = "https://youtu.be/00000000001", Destination = temp.Path, Status = JobStatus.Paused, Title = "Música antiga" };
        await new LibraryStore(profile).SaveAsync(new() { Settings = new() { Destination = temp.Path }, Jobs = [old] }, TestContext.Current.CancellationToken);
        await using var vm = new MainViewModel(); await vm.InitializeAsync(Path.Combine(temp.Path, "missing"), profile, null);
        var window = new MainWindow(vm, false) { Width = width, Height = 960, RequestedThemeVariant = light ? ThemeVariant.Light : ThemeVariant.Dark }; window.Show(); Render();
        vm.OpenSettings(); vm.DraftFormat = vm.AudioFormatOptions.Single(o => o.Key == "opus"); vm.DraftCover = true; vm.DraftNumberTracks = true; vm.DraftNaming = vm.NamingOptions.Single(o => o.Key == "track-title"); Render();
        Assert.False(window.FindControl<RadioButton>("BestQualityOption")!.IsEffectivelyEnabled); Assert.Equal("mp3", vm.Settings.AudioFormat);
        if (Environment.GetEnvironmentVariable("YTMUSICRUSH_VISUAL_DIR") is { } directory) { Directory.CreateDirectory(directory); using var image = window.CaptureRenderedFrame(); image!.Save(Path.Combine(directory, $"audio-config-{width}-{light}.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default); }
        await vm.SaveSettingsAsync(); Render(); Assert.Equal("opus", vm.Settings.AudioFormat); Assert.Contains("OPUS", vm.DownloadLabel); Assert.False(vm.QuickIsMp3); Assert.Contains("original", vm.QualityLabel);
        Assert.Equal("mp3", vm.Jobs[0].AudioFormat); Assert.False(vm.Jobs[0].EmbedCover); Assert.True(window.FindControl<Border>("DropCard")!.Bounds.Height <= (width < 800 ? 270 : 192));
        var action = window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "TrackActionButton"); Assert.True(action.GetVisualAncestors().OfType<Border>().First(b => b.Classes.Contains("card")).Bounds.Height <= 104);
        vm.Jobs[0].Status = JobStatus.Verifying; Render(); Assert.True(vm.Jobs[0].IsProgressIndeterminate); Assert.Contains("Verificando", vm.Jobs[0].StatusText);
        window.Close(); await vm.DisposeAsync(); var reopened = await new LibraryStore(profile).LoadAsync(TestContext.Current.CancellationToken);
        Assert.Equal("opus", reopened.Settings.AudioFormat); Assert.True(reopened.Settings.EmbedCover); Assert.Equal("track-title", reopened.Settings.NamingPattern); Assert.Equal("mp3", Assert.Single(reopened.Jobs).AudioFormat);
    }
}
