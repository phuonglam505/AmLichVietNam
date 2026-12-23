using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using AvPath = Avalonia.Controls.Shapes.Path;

namespace AmLichUbuntu.Services;

/// <summary>
/// Crisp 24x24 Lucide/Fluent-style vector icons for Ubuntu Linux
/// (avoids inconsistent Noto Emoji / DejaVu symbol rendering across Ubuntu desktops).
/// </summary>
public enum UbuntuIconKind
{
    DragGrip,
    ShuffleBg,
    LockClosed,
    LockOpen,
    ChevronUp,
    ChevronDown,
    ChevronLeft,
    ChevronRight,
    Settings,
    Minimize,
    Locate,
    Refresh,
    Bell,
    BellRing,
    CalendarPlus,
    Calendar,
    Search,
    Edit,
    Close,
    Check,
    Pin,
    VolumeOn,
    VolumeOff
}

public static class UbuntuIconFactory
{
    public static Control Create(
        UbuntuIconKind kind,
        double size = 14,
        IBrush? brush = null,
        double strokeThickness = 1.9)
    {
        var canvas = new Canvas { Width = 24, Height = 24 };
        IBrush stroke = brush ?? Brushes.White;

        switch (kind)
        {
            case UbuntuIconKind.DragGrip:
                foreach (double x in new[] { 8.5, 15.5 })
                {
                    foreach (double y in new[] { 5.5, 12.0, 18.5 })
                    {
                        var dot = new Ellipse { Width = 2.8, Height = 2.8, Fill = stroke };
                        Canvas.SetLeft(dot, x - 1.4);
                        Canvas.SetTop(dot, y - 1.4);
                        canvas.Children.Add(dot);
                    }
                }
                break;

            case UbuntuIconKind.ShuffleBg:
                AddPath(canvas, "M 4,6 A 2,2 0 0 1 6,4 L 18,4 A 2,2 0 0 1 20,6 L 20,18 A 2,2 0 0 1 18,20 L 6,20 A 2,2 0 0 1 4,18 Z", stroke, strokeThickness);
                AddPath(canvas, "M 4.5,16.5 L 9.5,11.5 L 13.5,15.5 L 16,13 L 19.5,16.5", stroke, strokeThickness);
                AddDot(canvas, 9, 8.5, 1.3, stroke);
                break;

            case UbuntuIconKind.LockClosed:
                AddPath(canvas, "M 5,11 L 19,11 A 2,2 0 0 1 21,13 L 21,19 A 2,2 0 0 1 19,21 L 5,21 A 2,2 0 0 1 3,19 L 3,13 A 2,2 0 0 1 5,11 Z", stroke, strokeThickness);
                AddPath(canvas, "M 7.5,11 L 7.5,7.5 A 4.5,4.5 0 0 1 16.5,7.5 L 16.5,11", stroke, strokeThickness);
                AddDot(canvas, 12, 16, 1.4, stroke);
                break;

            case UbuntuIconKind.LockOpen:
                AddPath(canvas, "M 5,11 L 19,11 A 2,2 0 0 1 21,13 L 21,19 A 2,2 0 0 1 19,21 L 5,21 A 2,2 0 0 1 3,19 L 3,13 A 2,2 0 0 1 5,11 Z", stroke, strokeThickness);
                AddPath(canvas, "M 7.5,11 L 7.5,7.5 A 4.5,4.5 0 0 1 16.1,5.6", stroke, strokeThickness);
                AddDot(canvas, 12, 16, 1.3, stroke);
                break;

            case UbuntuIconKind.ChevronUp:
                AddPath(canvas, "M 6,15 L 12,9 L 18,15", stroke, strokeThickness + 0.2);
                break;

            case UbuntuIconKind.ChevronDown:
                AddPath(canvas, "M 6,9 L 12,15 L 18,9", stroke, strokeThickness + 0.2);
                break;

            case UbuntuIconKind.ChevronLeft:
                AddPath(canvas, "M 15,6 L 9,12 L 15,18", stroke, strokeThickness + 0.2);
                break;

            case UbuntuIconKind.ChevronRight:
                AddPath(canvas, "M 9,6 L 15,12 L 9,18", stroke, strokeThickness + 0.2);
                break;

            case UbuntuIconKind.Settings:
                AddPath(canvas, "M 12,8.6 A 3.4,3.4 0 1 0 12,15.4 A 3.4,3.4 0 1 0 12,8.6 Z", stroke, strokeThickness);
                AddPath(canvas, "M 19.4,15 A 1.65,1.65 0 0 0 19.73,16.82 L 19.79,16.88 A 2,2 0 1 1 16.96,19.71 L 16.9,19.65 A 1.65,1.65 0 0 0 15.08,19.32 A 1.65,1.65 0 0 0 14.08,20.83 L 14.08,21 A 2,2 0 1 1 10.08,21 L 10.08,20.91 A 1.65,1.65 0 0 0 9,19.4 A 1.65,1.65 0 0 0 7.18,19.73 L 7.12,19.79 A 2,2 0 1 1 4.29,16.96 L 4.35,16.9 A 1.65,1.65 0 0 0 4.68,15.08 A 1.65,1.65 0 0 0 3.17,14.08 L 3,14.08 A 2,2 0 1 1 3,10.08 L 3.09,10.08 A 1.65,1.65 0 0 0 4.6,9 A 1.65,1.65 0 0 0 4.27,7.18 L 4.21,7.12 A 2,2 0 1 1 7.04,4.29 L 7.1,4.35 A 1.65,1.65 0 0 0 8.92,4.68 L 9,4.68 A 1.65,1.65 0 0 0 10,3.17 L 10,3 A 2,2 0 1 1 14,3 L 14,3.09 A 1.65,1.65 0 0 0 15,4.6 A 1.65,1.65 0 0 0 16.82,4.27 L 16.88,4.21 A 2,2 0 1 1 19.71,7.04 L 19.65,7.1 A 1.65,1.65 0 0 0 19.32,8.92 L 19.32,9 A 1.65,1.65 0 0 0 20.83,10 L 21,10 A 2,2 0 1 1 21,14 L 20.91,14 A 1.65,1.65 0 0 0 19.4,15 Z", stroke, strokeThickness - 0.15);
                break;

            case UbuntuIconKind.Minimize:
                AddPath(canvas, "M 5,12 L 19,12", stroke, strokeThickness + 0.3);
                break;

            case UbuntuIconKind.Locate:
                AddPath(canvas, "M 12,5.5 A 6.5,6.5 0 1 0 12,18.5 A 6.5,6.5 0 1 0 12,5.5 Z", stroke, strokeThickness);
                AddPath(canvas, "M 12,2.5 L 12,5.5 M 12,18.5 L 12,21.5 M 2.5,12 L 5.5,12 M 18.5,12 L 21.5,12", stroke, strokeThickness);
                AddDot(canvas, 12, 12, 2.0, stroke);
                break;

            case UbuntuIconKind.Refresh:
                AddPath(canvas, "M 20,12 A 8,8 0 1 1 17.65,6.35 L 20,8.5", stroke, strokeThickness);
                AddPath(canvas, "M 20,4 L 20,8.5 L 15.5,8.5", stroke, strokeThickness);
                break;

            case UbuntuIconKind.Bell:
                AddPath(canvas, "M 6,8.5 A 6,6 0 0 1 18,8.5 C 18,14 20,16 20,16 L 4,16 C 4,16 6,14 6,8.5 Z", stroke, strokeThickness);
                AddPath(canvas, "M 10,19.5 A 2.1,2.1 0 0 0 14,19.5", stroke, strokeThickness);
                break;

            case UbuntuIconKind.BellRing:
                AddPath(canvas, "M 6.5,9 A 5.5,5.5 0 0 1 17.5,9 C 17.5,14 19.5,16 19.5,16 L 4.5,16 C 4.5,16 6.5,14 6.5,9 Z", stroke, strokeThickness);
                AddPath(canvas, "M 10,19.5 A 2.1,2.1 0 0 0 14,19.5", stroke, strokeThickness);
                AddPath(canvas, "M 3.2,6.2 A 9.5,9.5 0 0 1 6,3.4 M 20.8,6.2 A 9.5,9.5 0 0 0 18,3.4", stroke, strokeThickness - 0.1);
                break;

            case UbuntuIconKind.CalendarPlus:
                AddPath(canvas, "M 5,5 L 19,5 A 2,2 0 0 1 21,7 L 21,19 A 2,2 0 0 1 19,21 L 5,21 A 2,2 0 0 1 3,19 L 3,7 A 2,2 0 0 1 5,5 Z", stroke, strokeThickness);
                AddPath(canvas, "M 8,3 L 8,7 M 16,3 L 16,7 M 3,10 L 21,10", stroke, strokeThickness);
                AddPath(canvas, "M 12,13 L 12,18 M 9.5,15.5 L 14.5,15.5", stroke, strokeThickness);
                break;

            case UbuntuIconKind.Calendar:
                AddPath(canvas, "M 5,5 L 19,5 A 2,2 0 0 1 21,7 L 21,19 A 2,2 0 0 1 19,21 L 5,21 A 2,2 0 0 1 3,19 L 3,7 A 2,2 0 0 1 5,5 Z", stroke, strokeThickness);
                AddPath(canvas, "M 8,3 L 8,7 M 16,3 L 16,7 M 3,10 L 21,10", stroke, strokeThickness);
                AddDot(canvas, 8.5, 14.5, 1.1, stroke);
                AddDot(canvas, 12, 14.5, 1.1, stroke);
                AddDot(canvas, 15.5, 14.5, 1.1, stroke);
                break;

            case UbuntuIconKind.Search:
                AddPath(canvas, "M 10.5,4 A 6.5,6.5 0 1 0 10.5,17 A 6.5,6.5 0 1 0 10.5,4 Z", stroke, strokeThickness);
                AddPath(canvas, "M 15.5,15.5 L 20.5,20.5", stroke, strokeThickness + 0.2);
                break;

            case UbuntuIconKind.Edit:
                AddPath(canvas, "M 16.5,4.5 L 19.5,7.5 L 8.5,18.5 L 4.5,19.5 L 5.5,15.5 Z", stroke, strokeThickness);
                AddPath(canvas, "M 14,7 L 17,10", stroke, strokeThickness - 0.1);
                break;

            case UbuntuIconKind.Close:
                AddPath(canvas, "M 6.5,6.5 L 17.5,17.5 M 17.5,6.5 L 6.5,17.5", stroke, strokeThickness + 0.1);
                break;

            case UbuntuIconKind.Check:
                AddPath(canvas, "M 5,12.5 L 10,17.5 L 19.5,7", stroke, strokeThickness + 0.3);
                break;

            case UbuntuIconKind.Pin:
                AddPath(canvas, "M 12,17 L 12,22", stroke, strokeThickness);
                AddPath(canvas, "M 5,17 L 19,17 L 17,12 L 17,6 L 18.5,4 L 5.5,4 L 7,6 L 7,12 Z", stroke, strokeThickness);
                break;

            case UbuntuIconKind.VolumeOn:
                AddPath(canvas, "M 4,9.5 L 8.5,9.5 L 13.5,5.5 L 13.5,18.5 L 8.5,14.5 L 4,14.5 Z", stroke, strokeThickness);
                AddPath(canvas, "M 16.8,9 A 4.2,4.2 0 0 1 16.8,15 M 19.3,6.5 A 7.8,7.8 0 0 1 19.3,17.5", stroke, strokeThickness);
                break;

            case UbuntuIconKind.VolumeOff:
                AddPath(canvas, "M 4,9.5 L 8.5,9.5 L 13.5,5.5 L 13.5,18.5 L 8.5,14.5 L 4,14.5 Z", stroke, strokeThickness);
                AddPath(canvas, "M 16.5,9.5 L 21,14.5 M 21,9.5 L 16.5,14.5", stroke, strokeThickness);
                break;
        }

        return new Viewbox
        {
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
            Child = canvas
        };
    }

    private static void AddPath(Canvas canvas, string data, IBrush stroke, double thickness)
    {
        canvas.Children.Add(new AvPath
        {
            Data = Geometry.Parse(data),
            Stroke = stroke,
            StrokeThickness = thickness,
            StrokeLineCap = PenLineCap.Round,
            StrokeJoin = PenLineJoin.Round
        });
    }

    private static void AddDot(Canvas canvas, double cx, double cy, double r, IBrush fill)
    {
        var dot = new Ellipse { Width = r * 2, Height = r * 2, Fill = fill };
        Canvas.SetLeft(dot, cx - r);
        Canvas.SetTop(dot, cy - r);
        canvas.Children.Add(dot);
    }
}
