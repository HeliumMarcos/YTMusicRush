using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace YTMusicRush.App.Controls;

// Every symbol uses the same 24 x 24 canvas, independent of font metrics.
public sealed class SymbolIcon : Control
{
    public static readonly StyledProperty<string> KindProperty = AvaloniaProperty.Register<SymbolIcon, string>(nameof(Kind), "Music");
    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<SymbolIcon>();
    public string Kind { get => GetValue(KindProperty); set => SetValue(KindProperty, value); }
    public IBrush? Foreground { get => GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }
    private static readonly IReadOnlyDictionary<string, Geometry> Symbols = new Dictionary<string, string>
    {
        ["Minimize"] = "M5,12 H19", ["Maximize"] = "M5,5 H19 V19 H5 Z", ["Restore"] = "M8,5 V3 H21 V16 H19 M3,8 H16 V21 H3 Z",
        ["Close"] = "M5,5 L19,19 M19,5 L5,19", ["More"] = "M5,11 A1,1 0 1 1 5,13 A1,1 0 1 1 5,11 M12,11 A1,1 0 1 1 12,13 A1,1 0 1 1 12,11 M19,11 A1,1 0 1 1 19,13 A1,1 0 1 1 19,11",
        ["Settings"] = "M3,6 H7 M11,6 H21 M3,12 H13 M17,12 H21 M3,18 H6 M10,18 H21 M7,3 V9 M13,9 V15 M6,15 V21",
        ["Theme"] = "M12,2 V5 M12,19 V22 M2,12 H5 M19,12 H22 M5,5 L7,7 M17,17 L19,19 M5,19 L7,17 M17,7 L19,5 M17,12 A5,5 0 1 1 7,12 A5,5 0 1 1 17,12",
        ["Download"] = "M12,3 V16 M6,10 L12,16 L18,10 M3,17 V21 H21 V17",
        ["Cloud"] = "M19,16 A4,4 0 0 0 19,8 H18 A6,6 0 0 0 6,8 H5 A4,4 0 0 0 5,16 M12,12 V22 M8,18 L12,22 L16,18",
        ["Folder"] = "M3,7 H9 L11,4 H21 V20 H3 Z M3,8 H21", ["Check"] = "M4,12 L9,17 L20,6",
        ["Clipboard"] = "M8,5 H5 V21 H19 V5 H16 M8,3 H16 V8 H8 Z M8,12 H16 M8,16 H14",
        ["Trash"] = "M4,6 H20 M9,6 V3 H15 V6 M6,6 L7,21 H17 L18,6 M10,10 V17 M14,10 V17",
        ["Clock"] = "M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12 M12,7 V12 L16,14",
        ["Alert"] = "M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12 M12,7 V13 M12,16 H12.1",
        ["Key"] = "M14,9 A5,5 0 1 1 4,9 A5,5 0 1 1 14,9 M13,13 L21,21 M17,17 L20,14",
        ["Undo"] = "M9,5 L4,10 L9,15 M4,10 H15 A5,5 0 0 1 15,20 H11",
        ["Music"] = "M10,17 V5 L21,3 V15 M10,5 V9 L21,7 M10,17 A3,3 0 1 1 4,17 A3,3 0 1 1 10,17 M21,15 A3,3 0 1 1 15,15 A3,3 0 1 1 21,15",
        ["Grip"] = "M8,5 H9 M15,5 H16 M8,12 H9 M15,12 H16 M8,19 H9 M15,19 H16",
        ["Pause"] = "M8,5 V19 M16,5 V19", ["Play"] = "M7,4 L20,12 L7,20 Z", ["Retry"] = "M20,10 A8,8 0 1 0 19,18 M20,3 V10 H13",
        ["ArrowUp"] = "M12,21 V3 M5,10 L12,3 L19,10"
    }.ToDictionary(pair => pair.Key, pair => Geometry.Parse(pair.Value));
    static SymbolIcon() => AffectsRender<SymbolIcon>(KindProperty, ForegroundProperty);
    public SymbolIcon() { Width = 20; Height = 20; IsHitTestVisible = false; Focusable = false; }
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var scale = Math.Min(Bounds.Width, Bounds.Height) / 24;
        if (scale <= 0 || !Symbols.TryGetValue(Kind, out var geometry)) return;
        using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation((Bounds.Width - 24 * scale) / 2, (Bounds.Height - 24 * scale) / 2)))
            context.DrawGeometry(null, new Pen(Foreground ?? Brushes.White, 1.7, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), geometry);
    }
}
