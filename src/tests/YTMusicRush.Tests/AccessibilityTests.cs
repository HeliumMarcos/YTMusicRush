using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;
using YTMusicRush.App;
using YTMusicRush.App.Controls;
using YTMusicRush.Core;

namespace YTMusicRush.Tests;

[Collection("Avalonia UI")]
public sealed class AccessibilityTests
{
    [AvaloniaFact]
    public async Task SongMenuOpenedFromKeyboardIsAnchoredToItsButton()
    {
        await using var vm = new MainViewModel(); var job = new DownloadJob { Title = "Música no teclado", Status = JobStatus.Paused };
        vm.Jobs.Add(job); vm.VisibleJobs.Add(job); var window = new MainWindow(vm, false); window.Show(); Render();
        var button = window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "TrackMenuButton"); button.Focus(); Press(window, Key.Space); Render();
        Assert.True(button.ContextMenu!.IsOpen); Assert.Equal(PlacementMode.BottomEdgeAlignedRight, button.ContextMenu.Placement); Assert.Equal(button, button.ContextMenu.PlacementTarget);
        button.ContextMenu.Close(); Render(); window.Close();
    }
    [AvaloniaTheory]
    [InlineData("AudioFormatBox")] [InlineData("AudioNamingBox")] [InlineData("ConcurrentDownloadsOption")]
    public async Task EscapeDismissesSettingsSelectorBeforeClosingPanel(string selectorName)
    {
        await using var vm = new MainViewModel(); var window = new MainWindow(vm, false); window.Show(); Render();
        vm.OpenSettings(); Render(); vm.DraftLight = true;
        var selector = window.FindControl<ComboBox>(selectorName)!; selector.Focus(); selector.IsDropDownOpen = true; Render();
        Press(window, Key.Escape); Render();
        Assert.True(vm.IsSettingsOpen); Assert.True(vm.DraftLight); Assert.False(selector.IsDropDownOpen); Assert.True(selector.IsKeyboardFocusWithin);
        Press(window, Key.Escape); Render(); Assert.False(vm.IsSettingsOpen); Assert.Equal(ThemeVariant.Dark, Application.Current!.RequestedThemeVariant);
        window.Close();
    }
    [AvaloniaFact]
    public async Task RecoveryActionsIncludeSongAndErrorAndFollowMetadataChanges()
    {
        await using var vm = new MainViewModel(); var job = new DownloadJob { Title = "Primeira música", Status = JobStatus.Error, Error = "Sem conexão.", FailureKind = DownloadFailureKind.Network };
        vm.Jobs.Add(job); vm.VisibleJobs.Add(job); var window = new MainWindow(vm, false); window.Show(); Render();
        var action = window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "TrackRecoveryButton"); var peer = ControlAutomationPeer.CreatePeerForElement(action);
        Assert.Equal("Abrir no YouTube: Primeira música", peer.GetName()); Assert.Equal(job.Error, peer.GetHelpText());
        job.Title = "Título identificado"; job.FailureKind = DownloadFailureKind.DiskFull; job.Error = "Espaço insuficiente."; job.RefreshMetadata(); Render();
        Assert.Equal("Ver pasta: Título identificado", peer.GetName()); Assert.Equal(job.Error, peer.GetHelpText()); window.Close();
    }
    [AvaloniaFact]
    public void TextAndSemanticColorsMeetContrastInBothThemes()
    {
        static double Luminance(Color color) { static double Linear(byte value) { var v = value / 255d; return v <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4); } return .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B); }
        foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
        {
            Application.Current!.RequestedThemeVariant = theme;
            Color Get(string name) { Assert.True(Application.Current!.TryFindResource(name, theme, out var resource)); return Assert.IsAssignableFrom<ISolidColorBrush>(resource).Color; }
            foreach (var background in new[] { "AppBackground", "Surface", "InputSurface" })
            foreach (var foreground in new[] { "TextPrimary", "TextSecondary", "AccentText", "SuccessText", "ErrorText", "FocusBrush" })
            {
                var a = Luminance(Get(background)); var b = Luminance(Get(foreground)); var ratio = (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
                Assert.True(ratio >= 4.5, $"{theme.Key}: {foreground} sobre {background}: {ratio:F2}");
            }
        }
        Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
    }
    private static void Press(Window window, Key key, RawInputModifiers modifiers = RawInputModifiers.None) { window.KeyPress(key, modifiers, PhysicalKey.None, null); window.KeyRelease(key, modifiers, PhysicalKey.None, null); }
    private static void Render() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private static void Capture(Window window, string name)
    {
        var directory = Environment.GetEnvironmentVariable("YTMUSICRUSH_VISUAL_DIR"); if (directory is null) return;
        Directory.CreateDirectory(directory); using var image = window.CaptureRenderedFrame(); image!.Save(Path.Combine(directory, name + ".png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
    [AvaloniaTheory]
    [InlineData(640, 1.0)] [InlineData(880, 1.0)] [InlineData(1220, 1.0)]
    [InlineData(640, 1.5)] [InlineData(880, 1.5)] [InlineData(1220, 1.5)]
    [InlineData(640, 2.0)] [InlineData(880, 2.0)] [InlineData(1220, 2.0)]
    public async Task CaptionAndContentRemainAlignedAtAllWidthsAndScales(int width, double scale)
    {
        await using var vm = new MainViewModel(); var window = new MainWindow(vm, false) { Width = width, Height = 820 };
        window.SetRenderScaling(scale); window.Show(); Render();
        var buttons = new[] { "MinimizeButton", "MaximizeButton", "CloseWindowButton" }.Select(n => window.FindControl<Button>(n)!).ToArray();
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(40, buttons[i].Bounds.Width); Assert.Equal(32, buttons[i].Bounds.Height);
            var symbol = Assert.IsType<SymbolIcon>(buttons[i].Content); Assert.Equal(new Size(16, 16), symbol.Bounds.Size);
            var center = symbol.TranslatePoint(new Point(8, 8), buttons[i]); Assert.NotNull(center); Assert.Equal(20, center.Value.X, 2); Assert.Equal(16, center.Value.Y, 2);
            if (i > 0) Assert.Equal(buttons[i - 1].Bounds.Right, buttons[i].Bounds.Left);
        }
        var url = window.FindControl<TextBox>("UrlBox")!; var download = window.FindControl<Button>("DownloadButton")!;
        Assert.True(url.Bounds.Width >= 250); Assert.Equal(width < 800 ? 1 : 0, Grid.GetRow(download));
        var scroll = window.FindControl<ScrollViewer>("MainScroll")!; Assert.True(scroll.Extent.Width <= scroll.Viewport.Width + 1);
        foreach (var theme in new[] { ThemeVariant.Dark, ThemeVariant.Light })
        {
            window.RequestedThemeVariant = theme; Render(); Capture(window, $"layout-{width}-{scale * 100:0}-{theme.Key}");
            vm.OpenSettings(); Render(); Assert.True(window.FindControl<Border>("SettingsPanel")!.Bounds.Width <= window.ClientSize.Width);
            Assert.True(window.FindControl<Button>("SaveSettingsButton")!.Bounds.Height >= 40); vm.IsSettingsOpen = false;
        }
        window.Close();
    }
    [AvaloniaFact]
    public async Task KeyboardFocusIsTrappedAndRestoredAndCaptionUsesRestoreIcon()
    {
        await using var vm = new MainViewModel(); var window = new MainWindow(vm, false); window.Show(); Render();
        var url = window.FindControl<TextBox>("UrlBox")!; url.Focus();
        Press(window, Key.OemComma, RawInputModifiers.Control); Render();
        Assert.True(vm.IsSettingsOpen); Assert.True(window.FindControl<Button>("CloseSettingsButton")!.IsFocused);
        var panel = window.FindControl<Border>("SettingsPanel")!;
        for (var i = 0; i < 80; i++) { Press(window, Key.Tab); Render(); Assert.True(panel.IsKeyboardFocusWithin); }
        for (var i = 0; i < 40; i++) { Press(window, Key.Tab, RawInputModifiers.Shift); Render(); Assert.True(panel.IsKeyboardFocusWithin); }
        Press(window, Key.Escape); Render(); Assert.False(vm.IsSettingsOpen); Assert.True(url.IsFocused);
        window.FindControl<Button>("SettingsButton")!.Focus(); Press(window, Key.L, RawInputModifiers.Control); Render(); Assert.True(url.IsFocused);
        window.WindowState = WindowState.Maximized; Render(); Assert.Equal("Restore", window.FindControl<SymbolIcon>("MaximizeIcon")!.Kind); Assert.Equal("Restaurar janela", AutomationProperties.GetName(window.FindControl<Button>("MaximizeButton")!));
        window.WindowState = WindowState.Normal; Render(); Assert.Equal("Maximize", window.FindControl<SymbolIcon>("MaximizeIcon")!.Kind); window.Close();
    }
    [AvaloniaFact]
    public async Task ThemePreviewsCanBeCancelledAndSystemChoicePersists()
    {
        using var temp = new TempDirectory(); await using var vm = new MainViewModel(); await vm.InitializeAsync(Path.Combine(temp.Path, "missing"), Path.Combine(temp.Path, "profile"), null);
        vm.OpenSettings(); vm.DraftLight = true; Assert.Equal(ThemeVariant.Light, Application.Current!.RequestedThemeVariant); Assert.Equal("dark", vm.Settings.Theme);
        vm.IsSettingsOpen = false; Assert.Equal(ThemeVariant.Dark, Application.Current.RequestedThemeVariant);
        vm.OpenSettings(); vm.DraftSystem = true; Assert.Equal(ThemeVariant.Default, Application.Current.RequestedThemeVariant); await vm.SaveSettingsAsync();
        Assert.Equal("system", (await new LibraryStore(Path.Combine(temp.Path, "profile")).LoadAsync(TestContext.Current.CancellationToken)).Settings.Theme);
        Application.Current.RequestedThemeVariant = ThemeVariant.Dark;
    }
    [AvaloniaFact]
    public async Task CaptionButtonsMinimizeMaximizeRestoreAndCloseTheWindow()
    {
        await using var vm = new MainViewModel(); var window = new MainWindow(vm, false); window.Show(); Render();
        window.FindControl<Button>("MinimizeButton")!.RaiseEvent(new(Button.ClickEvent)); Assert.Equal(WindowState.Minimized, window.WindowState);
        window.WindowState = WindowState.Normal;
        window.FindControl<Button>("MaximizeButton")!.RaiseEvent(new(Button.ClickEvent)); Assert.Equal(WindowState.Maximized, window.WindowState);
        window.FindControl<Button>("MaximizeButton")!.RaiseEvent(new(Button.ClickEvent)); Assert.Equal(WindowState.Normal, window.WindowState);
        window.FindControl<Button>("CloseWindowButton")!.RaiseEvent(new(Button.ClickEvent)); Render(); Assert.False(window.IsVisible);
    }
    [AvaloniaFact]
    public async Task JobsExposeNamesAndStatusWithoutRelyingOnColor()
    {
        await using var vm = new MainViewModel(); var job = new DownloadJob { Title = "Uma música longa para conferir o leitor de tela", Status = JobStatus.Paused, Duration = 240, BestQuality = true };
        vm.Jobs.Add(job); vm.VisibleJobs.Add(job); var window = new MainWindow(vm, false) { Width = 640 }; window.Show(); Render();
        var action = window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "TrackActionButton");
        Assert.Equal("Retomar: " + job.Title, ControlAutomationPeer.CreatePeerForElement(action)!.GetName());
        Assert.Equal("Retomar: " + job.Title, AutomationProperties.GetName(action)); Assert.True(action.Bounds.Height >= 24);
        job.Status = JobStatus.Error; job.Error = "Sem conexão. Confira sua internet."; job.FailureKind = DownloadFailureKind.Network; job.RefreshMetadata(); Render();
        Assert.Equal("Tentar novamente: " + job.Title, ControlAutomationPeer.CreatePeerForElement(action)!.GetName()); Capture(window, "fila-erro-compacta");
        Assert.Equal("Não foi possível baixar", job.StatusText); Assert.Contains(job.Title, job.StatusAccessibleName);
        job.Status = JobStatus.Converting; Assert.True(job.IsProgressIndeterminate); Assert.Empty(job.ProgressText);
        job.Status = JobStatus.Downloading; job.Progress = 42; Assert.False(job.IsProgressIndeterminate); Assert.Equal("42%", job.ProgressText);
        window.Close();
    }
    [AvaloniaFact]
    public async Task DesktopLayoutKeepsCompactDensity()
    {
        await using var vm = new MainViewModel(); var job = new DownloadJob { Title = "Música", Status = JobStatus.Paused };
        vm.Jobs.Add(job); vm.VisibleJobs.Add(job); var window = new MainWindow(vm, false) { Width = 1220, Height = 960 }; window.Show(); Render();
        Assert.Equal(32, window.FindControl<Grid>("TitleBar")!.Bounds.Height);
        Assert.Equal(86, window.FindControl<Border>("Header")!.Bounds.Height);
        Assert.True(window.FindControl<Border>("DropCard")!.Bounds.Height <= 192);
        var action = window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "TrackActionButton");
        var card = action.GetVisualAncestors().OfType<Border>().First(b => b.Classes.Contains("card")); Assert.True(card.Bounds.Height <= 104);
        Assert.Equal(12, window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "Música").FontSize);
        Capture(window, "densidade-compacta"); window.Close();
    }
}
