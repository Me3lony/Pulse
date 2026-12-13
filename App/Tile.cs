global using System.Windows;
global using System.Windows.Media;
global using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Globalization;
namespace Pulse;

record Layout(Device[] Visible, Orientation Flow, double Limit);
public class Tile : FrameworkElement
{
    static readonly Dictionary<string, string> paths = new()
    {
        ["mouse"] = "M12 2 C6 2 5 6 5 12 C5 18 7 22 12 22 C17 22 19 18 19 12 C19 6 18 2 12 2 Z M12 6V10",
        ["keys"] = "M3 5H21Q23 5 23 7V17Q23 19 21 19H3Q1 19 1 17V7Q1 5 3 5Z M5 9H5.4M9.5 9H10M14 9H14.5M18.5 9H19 M5 12H5.4M9.5 12H10M14 12H14.5M18.5 12H19 M8 15H16",
        ["audio"] = "M2 14V12 A10 10 0 0 1 22 12V14 M2 14Q2 12 4 12H7V21H5Q2 21 2 18Z M22 14Q22 12 20 12H17V21H19Q22 21 22 18Z",
        ["pad"] = "M8 6H16Q21 5 22 14Q24 23 17 17L15 15H9L7 17Q0 23 2 14Q3 5 8 6Z M5 11H9M7 9V13M16 12H16.3M18 10H18.3",
        ["device"] = "M5 6H19Q21 6 21 8V18Q21 20 19 20H5Q3 20 3 18V8Q3 6 5 6Z M8 3H16 M8 13H16"
    };
    public static string Kind(Device device)
    {
        var name = (device.Name + " " + device.Data.Model).ToLowerInvariant();
        bool Has(params string[] tokens) => tokens.Any(name.Contains);
        if (device.Data.Source == Source.GameController || Has("xbox", "dualsense", "gamepad", "controller")) return "pad";
        if (Has("keyboard", "keys", "клав", "keychron")) return "keys";
        if (Has("mouse", "мыш", "mx master", "superlight", "viper", "deathadder")) return "mouse";
        if (Has("airpod", "buds", "науш", "head", "arctis", "wh-", "cloud", "гарнит")) return "audio";
        return "device";
    }
    Widget Host => (Widget)Window.GetWindow(this);
    public Tile()
    {
        Loaded += (_, _) =>
        {
            if (DataContext is not Device d) return;
            ToolTip = d.Name + "  ·  " + Host.Status(d);
            if (!SystemParameters.ClientAreaAnimation) return;
            Opacity = 0;
            BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(220)));
            if (d.Data.Charging == true)
                BeginAnimation(GlowProperty, new DoubleAnimation(.35, 1, TimeSpan.FromMilliseconds(950))
                { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
        };
        MouseEnter += (_, _) => InvalidateVisual();
        MouseLeave += (_, _) => InvalidateVisual();
    }
    static readonly DependencyProperty GlowProperty = DependencyProperty.Register("Glow", typeof(double), typeof(Tile),
        new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender));
    protected override Size MeasureOverride(Size constraint) => Window.GetWindow(this) is Widget w ? w.State.Mode switch
    {
        Mode.Minimal => new(78, 36),
        Mode.Horizontal => new(108, 52),
        Mode.Vertical => new(68, 76),
        Mode.Compact => new(252, 52),
        Mode.Detailed => new(310, 76),
        _ => new(100, 112)
    } : new(100, 112);
    protected override void OnRender(DrawingContext dc)
    {
        if (DataContext is not Device d || Window.GetWindow(this) is not Widget w) return;
        var mode = w.State.Mode;
        var fg = w.Foreground;
        var muted = w.Muted;
        var accent = d.Data.Level is null ? muted : d.Data.Level <= d.Threshold && d.Data.Charging != true
            ? Widget.Paint(w.Light ? "#B84220" : "#FF9977") : w.Accent;
        var track = Widget.Paint(w.Light ? "#18001817" : "#26FFFFFF");
        if (IsMouseOver) dc.DrawRoundedRectangle(track, null, new Rect(RenderSize), 14, 14);
        void Text(string s, double x, double y, double size, Brush ink, TextAlignment align = TextAlignment.Left, double width = 200, bool bold = false)
        {
            var t = new FormattedText(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, bold ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal),
                size, ink, VisualTreeHelper.GetDpi(this).PixelsPerDip)
            { MaxTextWidth = width, MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis, TextAlignment = align };
            dc.DrawText(t, new Point(x - (align == TextAlignment.Center ? width / 2 : align == TextAlignment.Right ? width : 0), y));
        }
        void Icon(double x, double y, double scale)
        {
            dc.PushTransform(new TranslateTransform(x - 12 * scale, y - 12 * scale));
            dc.PushTransform(new ScaleTransform(scale, scale));
            dc.DrawGeometry(null, new Pen(d.Data.Level == null ? muted : fg, 1.7)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            }, Geometry.Parse(paths[Kind(d)]));
            dc.Pop(); dc.Pop();
            if (d.Data.Charging == true)
            {
                dc.PushOpacity((double)GetValue(GlowProperty));
                dc.PushTransform(new TranslateTransform(x + 9, y - 16));
                dc.DrawGeometry(accent, null, Geometry.Parse("M7 0L0 9H4L2 16L11 6H7Z"));
                dc.Pop(); dc.Pop();
            }
        }
        void Bar(double x, double y, double width)
        {
            dc.DrawRoundedRectangle(track, null, new(x, y, width, 4), 2, 2);
            if (d.Data.Level is > 0) dc.DrawRoundedRectangle(accent, null, new(x, y, width * d.Data.Level.Value / 100, 4), 2, 2);
        }
        switch (mode)
        {
            case Mode.Rings:
                dc.DrawEllipse(null, new Pen(track, 5), new(50, 41), 32, 32);
                if (d.Data.Level is int n && n > 0)
                {
                    var p = new Pen(accent, 5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                    double a = n * Math.PI / 50;
                    if (n == 100) dc.DrawEllipse(null, p, new(50, 41), 32, 32);
                    else
                    {
                        var arc = new StreamGeometry();
                        using (var ctx = arc.Open())
                        {
                            ctx.BeginFigure(new(50, 9), false, false);
                            ctx.ArcTo(new(50 + 32 * Math.Sin(a), 41 - 32 * Math.Cos(a)), new(32, 32), 0, n > 50, SweepDirection.Clockwise, true, false);
                        }
                        dc.DrawGeometry(null, p, arc);
                    }
                }
                Icon(50, 41, 1.16);
                Text(d.Percent, 50, 79, 18, fg, TextAlignment.Center, 92, true);
                break;
            case Mode.Minimal:
                Icon(16, 18, .82); Text(d.Percent, 33, 8, 14, accent); break;
            case Mode.Vertical:
                Icon(34, 21, 1); Text(d.Percent, 34, 36, 15, fg, TextAlignment.Center, 64, true); Bar(11, 63, 46); break;
            case Mode.Horizontal:
                Icon(21, 24, 1); Text(d.Percent, 45, 7, 17, fg, bold: true); Bar(45, 34, 47); break;
            default:
                bool detail = mode == Mode.Detailed;
                var right = ActualWidth - 14;
                Icon(24, detail ? 35 : 25, 1.05);
                Text(d.Name, 49, detail ? 9 : 6, 14, fg, width: right - 112, bold: true);
                Text(d.Percent, right, detail ? 7 : 4, 16, accent, TextAlignment.Right, 62, true);
                if (detail) Text(w.Status(d), 49, 31, 12, muted, width: right - 49);
                Bar(49, detail ? 56 : 33, right - 49); break;
        }
    }
}
