using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using MediaBrush = System.Windows.Media.Brush;
using MediaColor = System.Windows.Media.Color;
using MediaPoint = System.Windows.Point;
using WpfPath = System.Windows.Shapes.Path;

namespace AmLichDesktop.Services;

/// <summary>
/// Renders crisp, multi-colored vector WPF weather icons (36x36 coordinate space)
/// so weather conditions look vivid and sharp instead of monochrome black Unicode glyphs.
/// </summary>
public static class WeatherIconFactory
{
    public static UIElement CreateIcon(int weatherCode, bool isDay)
    {
        var canvas = new Canvas { Width = 36, Height = 36 };

        switch (weatherCode)
        {
            case 0:
                if (isDay) DrawSun(canvas, 18, 18, 8.5, rays: true);
                else DrawMoonAndStars(canvas);
                break;

            case 1:
            case 2:
                if (isDay) DrawSun(canvas, 13, 12.5, 6.2, rays: true);
                else DrawMoonSmall(canvas, 12, 11);
                DrawCloud(canvas, offsetX: 3, offsetY: 6, scale: 0.92, isDarkStorm: false);
                break;

            case 3:
                DrawCloud(canvas, offsetX: 6, offsetY: 1, scale: 0.72, isDarkStorm: true);
                DrawCloud(canvas, offsetX: 1, offsetY: 6, scale: 0.95, isDarkStorm: false);
                break;

            case 45:
            case 48:
                DrawCloud(canvas, offsetX: 2, offsetY: 2, scale: 0.88, isDarkStorm: false);
                DrawFogBars(canvas);
                break;

            case 51:
            case 53:
            case 55:
            case 56:
            case 57:
            case 61:
            case 80:
            case 81:
                DrawCloud(canvas, offsetX: 2, offsetY: 1, scale: 0.90, isDarkStorm: false);
                DrawRaindrops(canvas, heavy: false);
                break;

            case 63:
            case 65:
            case 66:
            case 67:
                DrawCloud(canvas, offsetX: 2, offsetY: 1, scale: 0.90, isDarkStorm: true);
                DrawRaindrops(canvas, heavy: true);
                break;

            case 71:
            case 73:
            case 75:
            case 77:
            case 85:
            case 86:
                DrawCloud(canvas, offsetX: 2, offsetY: 1, scale: 0.90, isDarkStorm: false);
                DrawSnowflakes(canvas);
                break;

            case 82:
            case 95:
            case 96:
            case 99:
                DrawCloud(canvas, offsetX: 2, offsetY: 0, scale: 0.88, isDarkStorm: true);
                DrawLightning(canvas);
                DrawRaindrops(canvas, heavy: false);
                break;

            default:
                if (isDay) DrawSun(canvas, 13, 12.5, 6.2, rays: true);
                else DrawMoonSmall(canvas, 12, 11);
                DrawCloud(canvas, offsetX: 3, offsetY: 6, scale: 0.90, isDarkStorm: false);
                break;
        }

        return new Viewbox
        {
            Width = 32,
            Height = 32,
            Stretch = Stretch.Uniform,
            Child = canvas
        };
    }

    private static void DrawSun(Canvas canvas, double cx, double cy, double radius, bool rays)
    {
        if (rays)
        {
            var rayBrush = new SolidColorBrush(MediaColor.FromRgb(251, 191, 36));
            for (int i = 0; i < 8; i++)
            {
                double angle = i * Math.PI / 4.0;
                double r1 = radius + 2.2;
                double r2 = radius + 5.2;
                var line = new Line
                {
                    X1 = cx + Math.Cos(angle) * r1,
                    Y1 = cy + Math.Sin(angle) * r1,
                    X2 = cx + Math.Cos(angle) * r2,
                    Y2 = cy + Math.Sin(angle) * r2,
                    Stroke = rayBrush,
                    StrokeThickness = 2.0,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                canvas.Children.Add(line);
            }
        }

        var sunBrush = new RadialGradientBrush(
            MediaColor.FromRgb(254, 240, 138),
            MediaColor.FromRgb(245, 158, 11));
        var sun = new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Fill = sunBrush,
            Stroke = new SolidColorBrush(MediaColor.FromRgb(217, 119, 6)),
            StrokeThickness = 0.8,
            Effect = new DropShadowEffect
            {
                Color = MediaColor.FromRgb(251, 191, 36),
                BlurRadius = 6,
                ShadowDepth = 0,
                Opacity = 0.55
            }
        };
        Canvas.SetLeft(sun, cx - radius);
        Canvas.SetTop(sun, cy - radius);
        canvas.Children.Add(sun);
    }

    private static void DrawMoonAndStars(Canvas canvas)
    {
        var moon = new WpfPath
        {
            Data = Geometry.Parse("M 21,8 A 10,10 0 1 0 28,24 A 8,8 0 1 1 21,8 Z"),
            Fill = new LinearGradientBrush(
                MediaColor.FromRgb(254, 249, 195),
                MediaColor.FromRgb(250, 204, 21),
                45),
            Stroke = new SolidColorBrush(MediaColor.FromRgb(217, 119, 6)),
            StrokeThickness = 0.7
        };
        canvas.Children.Add(moon);

        AddStarDot(canvas, 26, 9, 2.5);
        AddStarDot(canvas, 30, 14, 1.8);
    }

    private static void DrawMoonSmall(Canvas canvas, double x, double y)
    {
        var moon = new WpfPath
        {
            Data = Geometry.Parse("M 13,4 A 7,7 0 1 0 18,15 A 5.5,5.5 0 1 1 13,4 Z"),
            Fill = new SolidColorBrush(MediaColor.FromRgb(253, 224, 71))
        };
        Canvas.SetLeft(moon, x - 10);
        Canvas.SetTop(moon, y - 6);
        canvas.Children.Add(moon);
    }

    private static void AddStarDot(Canvas canvas, double x, double y, double size)
    {
        var star = new Ellipse
        {
            Width = size,
            Height = size,
            Fill = new SolidColorBrush(MediaColor.FromRgb(254, 240, 138))
        };
        Canvas.SetLeft(star, x);
        Canvas.SetTop(star, y);
        canvas.Children.Add(star);
    }

    private static void DrawCloud(Canvas canvas, double offsetX, double offsetY, double scale, bool isDarkStorm)
    {
        MediaBrush fill = isDarkStorm
            ? new LinearGradientBrush(MediaColor.FromRgb(148, 163, 184), MediaColor.FromRgb(71, 85, 105), 90)
            : new LinearGradientBrush(MediaColor.FromRgb(255, 255, 255), MediaColor.FromRgb(203, 213, 225), 90);

        MediaBrush stroke = isDarkStorm
            ? new SolidColorBrush(MediaColor.FromRgb(51, 65, 85))
            : new SolidColorBrush(MediaColor.FromRgb(148, 163, 184));

        var cloud = new WpfPath
        {
            Data = Geometry.Parse("M 9,22 L 26,22 A 5.5,5.5 0 0 0 26.5,11.2 A 7,7 0 0 0 13.2,8.5 A 5.5,5.5 0 0 0 9,22 Z"),
            Fill = fill,
            Stroke = stroke,
            StrokeThickness = 0.9,
            RenderTransform = new TransformGroup
            {
                Children =
                {
                    new ScaleTransform(scale, scale),
                    new TranslateTransform(offsetX, offsetY)
                }
            }
        };
        canvas.Children.Add(cloud);
    }

    private static void DrawRaindrops(Canvas canvas, bool heavy)
    {
        var dropBrush = new SolidColorBrush(MediaColor.FromRgb(56, 189, 248));
        double[] xs = heavy ? [9, 13.5, 18, 22.5, 27] : [11, 17.5, 24];
        for (int i = 0; i < xs.Length; i++)
        {
            double x = xs[i];
            double yTop = (i % 2 == 0) ? 24 : 26;
            var drop = new Line
            {
                X1 = x,
                Y1 = yTop,
                X2 = x - 1.8,
                Y2 = yTop + 5.2,
                Stroke = dropBrush,
                StrokeThickness = 2.0,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            canvas.Children.Add(drop);
        }
    }

    private static void DrawLightning(Canvas canvas)
    {
        var bolt = new Polygon
        {
            Points = new PointCollection
            {
                new MediaPoint(19, 18),
                new MediaPoint(14, 26),
                new MediaPoint(18, 26),
                new MediaPoint(15.5, 34),
                new MediaPoint(23, 24),
                new MediaPoint(19, 24)
            },
            Fill = new SolidColorBrush(MediaColor.FromRgb(250, 204, 21)),
            Stroke = new SolidColorBrush(MediaColor.FromRgb(202, 138, 4)),
            StrokeThickness = 0.6
        };
        canvas.Children.Add(bolt);
    }

    private static void DrawFogBars(Canvas canvas)
    {
        var fogBrush = new SolidColorBrush(MediaColor.FromRgb(148, 163, 184));
        double[] ys = [24.5, 28, 31.5];
        double[] x1s = [7, 10, 8];
        double[] x2s = [29, 27, 25];
        for (int i = 0; i < 3; i++)
        {
            canvas.Children.Add(new Line
            {
                X1 = x1s[i],
                Y1 = ys[i],
                X2 = x2s[i],
                Y2 = ys[i],
                Stroke = fogBrush,
                StrokeThickness = 2.0,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
        }
    }

    private static void DrawSnowflakes(Canvas canvas)
    {
        var snowBrush = new SolidColorBrush(MediaColor.FromRgb(186, 230, 253));
        double[] xs = [10, 17, 24, 13.5, 20.5];
        double[] ys = [25, 26, 25, 30, 30];
        for (int i = 0; i < xs.Length; i++)
        {
            var dot = new Ellipse { Width = 3.2, Height = 3.2, Fill = snowBrush };
            Canvas.SetLeft(dot, xs[i]);
            Canvas.SetTop(dot, ys[i]);
            canvas.Children.Add(dot);
        }
    }
}
