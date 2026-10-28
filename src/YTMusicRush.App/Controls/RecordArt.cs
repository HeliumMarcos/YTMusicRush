using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace YTMusicRush.App.Controls;

public sealed class RecordArt : Control
{
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var scale = Math.Min(Bounds.Width / 340, Bounds.Height / 240);
        using (context.PushTransform(Matrix.CreateScale(scale, scale)))
        {
            var orbit = new Pen(new SolidColorBrush(Color.Parse("#27232E")), 1);
            context.DrawEllipse(null, orbit, new Point(182, 115), 145, 100);
            context.DrawEllipse(null, orbit, new Point(182, 115), 165, 116);
            context.DrawEllipse(Brushes.Black, new Pen(new SolidColorBrush(Color.Parse("#36313B")), 1), new Point(222, 104), 87, 87);
            for (var i = 34; i < 85; i += 4) context.DrawEllipse(null, new Pen(new SolidColorBrush(Color.Parse("#25232B")), 1), new Point(222, 104), i, i);
            context.DrawEllipse(new SolidColorBrush(Color.Parse("#CC7283")), null, new Point(222, 104), 31, 31);
            context.DrawEllipse(new SolidColorBrush(Color.Parse("#16141B")), null, new Point(222, 104), 4, 4);
            using (context.PushTransform(Matrix.CreateRotation(-.14) * Matrix.CreateTranslation(48, 26)))
            {
                context.DrawRectangle(new SolidColorBrush(Color.Parse("#E7C3B1")), new Pen(new SolidColorBrush(Color.Parse("#F0D6C9")), 1), new Rect(0, 0, 160, 180));
                context.DrawEllipse(new SolidColorBrush(Color.Parse("#D98D78")), null, new Point(118, 73), 28, 28);
                var mountain = StreamGeometry.Parse("M0,140 L70,110 L125,120 L160,95 L160,180 L0,180 Z");
                context.DrawGeometry(new SolidColorBrush(Color.Parse("#8C9390")), null, mountain);
                context.DrawGeometry(new SolidColorBrush(Color.Parse("#3C5C59")), null, StreamGeometry.Parse("M0,160 L80,137 L160,122 L160,180 L0,180 Z"));
                DrawText(context, "THE EVERYDAY COLLECTION", 10, 11, 6, "#403B3B");
                DrawText(context, "GOOD\nTHINGS", 11, 34, 25, "#403B3B", FontWeight.Bold);
                DrawText(context, "on repeat.", 11, 89, 19, "#403B3B");
                DrawText(context, "SIDE A · YOUR FAVORITES", 10, 164, 5, "#ECDCD0");
            }
            context.DrawRectangle(new SolidColorBrush(Color.Parse("#BB365B")), new Pen(new SolidColorBrush(Color.Parse("#F36B92")), 1), new RoundedRect(new Rect(276, 155, 46, 46), 14));
            context.DrawGeometry(null, new Pen(Brushes.White, 2), StreamGeometry.Parse("M299,166 L299,187 M291,179 L299,187 L307,179"));
        }
    }
    private static void DrawText(DrawingContext context, string text, double x, double y, double size, string color, FontWeight weight = default)
    {
        var formatted = new FormattedText(text, System.Globalization.CultureInfo.GetCultureInfo("pt-BR"), FlowDirection.LeftToRight, new Typeface(FontFamily.Default, FontStyle.Normal, weight == default ? FontWeight.Normal : weight), size, new SolidColorBrush(Color.Parse(color)));
        context.DrawText(formatted, new Point(x, y));
    }
}
