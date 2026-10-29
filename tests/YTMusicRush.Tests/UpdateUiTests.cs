using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.Styling;
using Xunit;
using YTMusicRush.App;

namespace YTMusicRush.Tests;

[Collection("Avalonia UI")]
public sealed class UpdateUiTests
{
    [AvaloniaFact]
    public async Task BackgroundWindowHidesOnlyOnInitialOpen()
    {
        await using var vm = new MainViewModel(); var window = new MainWindow(vm, false, true); window.Show(); Dispatcher.UIThread.RunJobs();
        Assert.False(window.IsVisible); window.Show(); Dispatcher.UIThread.RunJobs(); Assert.True(window.IsVisible); window.Close();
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
        if (Environment.GetEnvironmentVariable("YTMUSICRUSH_VISUAL_DIR") is { } directory) { Directory.CreateDirectory(directory); using var image = window.CaptureRenderedFrame(); image!.Save(Path.Combine(directory, $"updates-{width}-{(light ? "light" : "dark")}.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default); }
        vm.UseGitHubCli = false; vm.AutoCheckUpdates = false; await vm.SaveSettingsAsync(); Assert.False(vm.Settings.UseGitHubCli); Assert.False(vm.Settings.CheckAppUpdates); window.Close();
    }
}
