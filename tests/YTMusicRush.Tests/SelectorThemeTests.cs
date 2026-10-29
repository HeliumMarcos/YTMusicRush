using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;
using YTMusicRush.App;

namespace YTMusicRush.Tests;

[Collection("Avalonia UI")]
public sealed class SelectorThemeTests
{
    private static void Render() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;
    [AvaloniaTheory]
    [InlineData(false)] [InlineData(true)]
    public async Task SelectorsAndPopupFollowThemeWithoutGrowing(bool light)
    {
        await using var vm = new MainViewModel(); var theme = light ? ThemeVariant.Light : ThemeVariant.Dark;
        var window = new MainWindow(vm, false) { RequestedThemeVariant = theme }; window.Show(); Render();
        Color Resource(string name) { Assert.True(window.TryFindResource(name, window.ActualThemeVariant, out var resource)); return ColorOf((IBrush)resource!); }
        var filter = window.FindControl<ComboBox>("StatusFilter")!;
        foreach (var name in new[] { "StatusFilter", "QueueSort" })
        {
            var box = window.FindControl<ComboBox>(name)!; Assert.Equal(32, box.Bounds.Height); Assert.Equal(new CornerRadius(11), box.CornerRadius);
            Assert.Equal(Resource("InputSurface"), ColorOf(box.Background)); Assert.Equal(Resource("BorderSubtle"), ColorOf(box.BorderBrush)); Assert.Equal(Resource("TextPrimary"), ColorOf(box.Foreground));
        }
        filter.Focus(NavigationMethod.Tab); Render(); var focus = filter.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "HighlightBackground");
        Assert.True(focus.IsVisible); Assert.Equal(Resource("FocusBrush"), ColorOf(focus.BorderBrush));
        filter.IsDropDownOpen = true; Render(); var popup = filter.GetVisualDescendants().OfType<Popup>().Single(); var border = Assert.IsType<Border>(popup.Child);
        Assert.Equal(Resource("Surface"), ColorOf(border.Background)); Assert.Equal(Resource("BorderSubtle"), ColorOf(border.BorderBrush)); Assert.Equal(new CornerRadius(11), border.CornerRadius);
        if (Environment.GetEnvironmentVariable("YTMUSICRUSH_VISUAL_DIR") is { } directory) { Directory.CreateDirectory(directory); using var image = window.CaptureRenderedFrame(); image!.Save(Path.Combine(directory, $"seletores-{(light ? "claro" : "escuro")}.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default); }
        filter.IsDropDownOpen = false; window.RequestedThemeVariant = light ? ThemeVariant.Dark : ThemeVariant.Light; Render(); Assert.Equal(Resource("InputSurface"), ColorOf(filter.Background));
        Assert.True(window.FindControl<Border>("DropCard")!.Bounds.Height <= 192); window.Close();
    }
}
