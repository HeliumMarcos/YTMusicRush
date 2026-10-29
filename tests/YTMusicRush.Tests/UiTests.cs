using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;
using YTMusicRush.App;
using YTMusicRush.Core;

[assembly: AvaloniaTestApplication(typeof(YTMusicRush.Tests.TestAppBuilder))]

namespace YTMusicRush.Tests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<YTMusicRush.App.App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).WithInterFont();
}

[CollectionDefinition("Avalonia UI", DisableParallelization = true)]
public sealed class AvaloniaUiCollection;

[Collection("Avalonia UI")]
public sealed class UiTests
{
    [AvaloniaFact]
    public async Task RecoveryActionAndTrackMenuUseCurrentJob()
    {
        await using var vm = new MainViewModel(); var job = new DownloadJob { Url = "https://youtu.be/jNQXAC9IVRw", Title = "Música de teste", Status = JobStatus.Error, Error = "Falha de conexão", FailureKind = DownloadFailureKind.Forbidden };
        vm.Jobs.Add(job); vm.VisibleJobs.Add(job);
        var window = new MainWindow(vm, false); window.Show(); Dispatcher.UIThread.RunJobs();
        var menuButton = window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "TrackMenuButton"); menuButton.ContextMenu!.Open(menuButton); Dispatcher.UIThread.RunJobs();
        Assert.All(menuButton.ContextMenu.Items.OfType<MenuItem>(), item => Assert.Equal(job.Id, item.Tag));
        menuButton.ContextMenu.Close(); Assert.Equal("Ver ferramentas", job.RecoveryLabel);
        vm.Recover(job); Assert.True(vm.IsSettingsOpen);
        window.Close();
    }
    [AvaloniaFact]
    public async Task ContinuousProgressIsSavedBeforeDownloadStops()
    {
        using var temp = new TempDirectory(); var profile = Path.Combine(temp.Path, "profile");
        await new LibraryStore(profile).SaveAsync(new() { Jobs = [new() { Url = "https://youtu.be/jNQXAC9IVRw", Destination = temp.Path, Status = JobStatus.Paused }] }, TestContext.Current.CancellationToken);
        await using var vm = new MainViewModel();
        await vm.InitializeAsync(Path.Combine(temp.Path, "missing-tools"), profile, null, new ContinuousProgressRunner());
        Assert.True(vm.HasRecovered);
        var window = new MainWindow(vm, false); window.Show(); Dispatcher.UIThread.RunJobs();
        Assert.True(window.FindControl<Border>("RecoveryBanner")!.IsEffectivelyVisible);
        var directory = Environment.GetEnvironmentVariable("YTMUSICRUSH_VISUAL_DIR");
        if (directory is not null) { Directory.CreateDirectory(directory); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); using var frame = window.CaptureRenderedFrame(); frame!.Save(Path.Combine(directory, "fila-recuperada.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default); }
        vm.Control(vm.Jobs.Single());
        var savedWhileRunning = false;
        for (var i = 0; i < 80; i++)
        {
            await Task.Delay(40, TestContext.Current.CancellationToken); Dispatcher.UIThread.RunJobs();
            var saved = await new LibraryStore(profile).LoadAsync(TestContext.Current.CancellationToken);
            if (saved.Jobs.Single().Progress > 5) { savedWhileRunning = vm.Jobs.Single().Status == JobStatus.Downloading; break; }
        }
        Assert.True(savedWhileRunning, "O progresso deve ser salvo enquanto os eventos continuam chegando.");
        await vm.DisposeAsync();
        Assert.Equal(JobStatus.Paused, (await new LibraryStore(profile).LoadAsync(TestContext.Current.CancellationToken)).Jobs.Single().Status);
        window.Close();
    }
    private sealed class ContinuousProgressRunner : IProcessRunner
    {
        public async Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> arguments, Action<string>? onLine, CancellationToken token)
        {
            var progress = 10;
            while (true) { onLine?.Invoke($"__PROGRESS__{{\"downloaded\":{progress++},\"total\":1000,\"speed\":100,\"eta\":10,\"status\":\"downloading\"}}"); await Task.Delay(30, token); }
        }
    }
    [AvaloniaFact]
    public void WindowRendersNewBrandAndEmptyQueue()
    {
        var vm = new MainViewModel(); var window = new MainWindow(vm, false); window.Show();
        Assert.Equal("YTMusicRush", window.Title);
        Assert.NotNull(window.FindControl<TextBox>("UrlBox"));
        Assert.False(window.FindControl<Button>("DownloadButton")!.IsEffectivelyEnabled);
        Assert.True(vm.IsEmpty); Assert.Equal("Dê play na sua coleção.", vm.EmptyTitle);
        window.Close();
    }
    [AvaloniaFact]
    public void DrawerEditsDraftWithoutChangingSavedSettings()
    {
        var vm = new MainViewModel(); var window = new MainWindow(vm, false); window.Show();
        vm.OpenSettingsCommand.Execute(null); Dispatcher.UIThread.RunJobs();
        Assert.True(vm.IsBest); Assert.False(vm.Is192);
        Assert.True(vm.DraftAutoPaste);
        Assert.True(window.FindControl<RadioButton>("BestQualityOption")!.IsChecked);
        Assert.True(vm.IsSettingsOpen); Assert.True(window.FindControl<Border>("SettingsPanel")!.IsEffectivelyVisible);
        vm.Is320 = true; Assert.Equal(320, vm.DraftQuality); Assert.Equal(192, vm.Settings.Quality);
        vm.CloseSettingsCommand.Execute(null); Assert.False(vm.IsSettingsOpen);
        vm.OpenSettingsCommand.Execute(null); Assert.Equal(192, vm.DraftQuality);
        Assert.True(vm.IsBest);
        window.Close();
    }
    [AvaloniaFact]
    public async Task PreferencesPersistAndThemeChanges()
    {
        using var temp = new TempDirectory(); var vm = new MainViewModel();
        await vm.InitializeAsync(Path.Combine(temp.Path, "missing-tools"), Path.Combine(temp.Path, "profile"), null);
        vm.OpenSettings(); vm.Is256 = true; vm.DraftAutoPaste = false; vm.DraftConcurrent = 4; vm.DraftLight = true; vm.DraftDestination = temp.Path;
        await vm.SaveSettingsAsync();
        Assert.Equal(256, vm.Settings.Quality); Assert.False(vm.Settings.AutoPaste); Assert.Equal("light", vm.Settings.Theme);
        Assert.False(vm.IsSettingsOpen);
        await vm.DisposeAsync();
        var reopened = await new YTMusicRush.Core.LibraryStore(Path.Combine(temp.Path, "profile")).LoadAsync();
        Assert.Equal(256, reopened.Settings.Quality); Assert.Equal(temp.Path, reopened.Settings.Destination);
        Assert.False(reopened.Settings.BestQuality);
        Assert.False(reopened.Settings.AutoPaste);
        Assert.Equal(4, reopened.Settings.MaxConcurrentDownloads);
    }
    [AvaloniaFact]
    public void FilterChangesEmptyMessagesAndRadioState()
    {
        var vm = new MainViewModel(); vm.CompletedCommand.Execute(null);
        Assert.True(vm.CompletedFilter); Assert.Equal("Suas músicas vão aparecer aqui.", vm.EmptyTitle);
        vm.OpenSettings(); vm.Is128 = true; Assert.True(vm.Is128); Assert.False(vm.Is192);
        vm.RestoreCommand.Execute(null); Assert.True(vm.IsBest); Assert.True(vm.DraftDark); Assert.True(vm.DraftAutoPaste);
    }

    [AvaloniaFact]
    public async Task RenderWindowAndDrawerWithoutLayoutOverflow()
    {
        using var temp = new TempDirectory(); await using var vm = new MainViewModel();
        var localTools = Environment.GetEnvironmentVariable("YTMUSICRUSH_RENDER_TOOLS");
        if (localTools is not null) { await vm.InitializeAsync(localTools, temp.Path, null); await vm.CheckEngineAsync(); }
        var window = new MainWindow(vm, false); window.Show();
        var directory = Environment.GetEnvironmentVariable("YTMUSICRUSH_VISUAL_DIR");
        Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame); Assert.True(frame.PixelSize.Width >= 880);
        if (directory is not null) { Directory.CreateDirectory(directory); frame.Save(Path.Combine(directory, "inicio.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default); }
        vm.OpenSettings(); Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        using var drawer = window.CaptureRenderedFrame(); Assert.NotNull(drawer);
        if (directory is not null) drawer.Save(Path.Combine(directory, "configuracoes.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        Assert.True(window.FindControl<Border>("SettingsPanel")!.Bounds.Width <= window.ClientSize.Width);
        Assert.Equal(2, window.FindControl<ComboBox>("ConcurrentDownloadsOption")!.SelectedItem);
        window.FindControl<StackPanel>("ToolsSection")!.BringIntoView(); Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        using var tools = window.CaptureRenderedFrame(); Assert.NotNull(tools);
        if (directory is not null) tools.Save(Path.Combine(directory, "ferramentas.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        vm.CloseSettingsCommand.Execute(null); Application.Current!.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
        Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        using var light = window.CaptureRenderedFrame(); Assert.NotNull(light);
        if (directory is not null) light.Save(Path.Combine(directory, "inicio-claro.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        Application.Current.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
        window.Close();
    }
}
