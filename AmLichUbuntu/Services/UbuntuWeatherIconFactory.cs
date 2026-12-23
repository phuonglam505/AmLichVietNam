using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using AvPath = Avalonia.Controls.Shapes.Path;

namespace AmLichUbuntu.Services;

/// <summary>
/// Rich Fluent-style multi-layered vector weather icons for Ubuntu Linux
/// (gradient sun with halo, glossy clouds, crescent moon + stars, teardrops, fog & snow).
/// </summary>
public static class UbuntuWeatherIconFactory
{
    private static readonly IBrush SunCoreBrush = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
        GradientStops =
        [
            new GradientStop(Color.Parse("#FFFEF08A"), 0),
            new GradientStop(Color.Parse("#FFFBBF24"), 0.55),
            new GradientStop(Color.Parse("#FFF59E0B"), 1)
        ]
    };

    private static readonly IBrush SunHaloBrush = new SolidColorBrush(Color.Parse("#38FBBF24"));
    private static readonly IBrush SunRayBrush = new SolidColorBrush(Color.Parse("#FFF59E0B"));

    private static readonly IBrush CloudMainBrush = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0.2, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(0.8, 1, RelativeUnit.Relative),
        GradientStops =
        [
            new GradientStop(Color.Parse("#FFFFFFFF"), 0),
            new GradientStop(Color.Parse("#FFE2E8F0"), 0.65),
            new GradientStop(Color.Parse("#FFCBD5E1"), 1)
        ]
    };

    private static readonly IBrush CloudDarkBrush = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0.2, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(0.8, 1, RelativeUnit.Relative),
        GradientStops =
        [
            new GradientStop(Color.Parse("#FFE2E8F0"), 0),
            new GradientStop(Color.Parse("#FF94A3B8"), 1)
        ]
    };

    private static readonly IBrush CloudStroke = new SolidColorBrush(Color.Parse("#9994A3B8"));
    private static readonly IBrush RainBrush = new SolidColorBrush(Color.Parse("#FF38BDF8"));
    private static readonly IBrush StormBoltBrush = new SolidColorBrush(Color.Parse("#FFFACC15"));
    private static readonly IBrush FogBrush = new SolidColorBrush(Color.Parse("#CC94A3B8"));
    private static readonly IBrush SnowBrush = new SolidColorBrush(Color.Parse("#FFBAE6FD"));

    private static readonly IBrush MoonBrush = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
        GradientStops =
        [
            new GradientStop(Color.Parse("#FFFEF9C3"), 0),
            new GradientStop(Color.Parse("#FFFDE047"), 1)
        ]
    };

    public static Control CreateIcon(int weatherCode, bool isDay)
    {
        var canvas = new Canvas { Width = 36, Height = 36 };

        if (weatherCode == 0)
        {
            if (isDay) AddSun(canvas, 18, 18, 7.6);
            else AddMoon(canvas, 18, 18, showStars: true);
        }
        else if (weatherCode is 1 or 2)
        {
            if (isDay) AddSun(canvas, 13.5, 13, 5.8);
            else AddMoon(canvas, 12.5, 12.5, showStars: false);
            AddCloud(canvas, 7.5, 13.5, isStormy: false);
        }
        else if (weatherCode is 45 or 48)
        {
            AddCloud(canvas, 5.5, 6.5, isStormy: false);
            AddFogLines(canvas);
        }
        else if (weatherCode is >= 71 and <= 77 or 85 or 86)
        {
            AddCloud(canvas, 5.5, 6.5, isStormy: false);
            AddSnow(canvas);
        }
        else if (weatherCode is >= 51 and <= 82)
        {
            bool heavy = weatherCode is >= 63 and <= 82;
            AddCloud(canvas, 5.5, 6.5, isStormy: heavy);
            AddRain(canvas, heavy);
        }
        else if (weatherCode >= 95)
        {
            AddCloud(canvas, 5.5, 5.5, isStormy: true);
            canvas.Children.Add(new AvPath
            {
                Data = Geometry.Parse("M 18.5,19 L 13,27.2 L 17.6,27.2 L 15.2,34.5 L 23.8,24.4 L 19,24.4 Z"),
                Fill = StormBoltBrush,
                Stroke = new SolidColorBrush(Color.Parse("#FFD97706")),
                StrokeThickness = 0.7,
                StrokeJoin = PenLineJoin.Round
            });
        }
        else
        {
            // Overcast (3): layered soft clouds
            AddBackCloud(canvas, 11, 8.5);
            AddCloud(canvas, 4.5, 12.5, isStormy: false);
        }

        return new Viewbox { Width = 32, Height = 32, Stretch = Stretch.Uniform, Child = canvas };
    }

    private static void AddSun(Canvas c, double cx, double cy, double r)
    {
        var halo = new Ellipse { Width = r * 3.1, Height = r * 3.1, Fill = SunHaloBrush };
        Canvas.SetLeft(halo, cx - r * 1.55);
        Canvas.SetTop(halo, cy - r * 1.55);
        c.Children.Add(halo);

        for (int i = 0; i < 8; i++)
        {
            double rad = i * Math.PI / 4.0;
            c.Children.Add(new Line
            {
                StartPoint = new Point(cx + Math.Cos(rad) * (r + 2.0), cy + Math.Sin(rad) * (r + 2.0)),
                EndPoint = new Point(cx + Math.Cos(rad) * (r + 4.5), cy + Math.Sin(rad) * (r + 4.5)),
                Stroke = SunRayBrush,
                StrokeThickness = 1.9,
                StrokeLineCap = PenLineCap.Round
            });
        }

        var sun = new Ellipse { Width = r * 2, Height = r * 2, Fill = SunCoreBrush };
        Canvas.SetLeft(sun, cx - r);
        Canvas.SetTop(sun, cy - r);
        c.Children.Add(sun);
    }

    private static void AddMoon(Canvas c, double cx, double cy, bool showStars)
    {
        var halo = new Ellipse { Width = 22, Height = 22, Fill = new SolidColorBrush(Color.Parse("#24FDE047")) };
        Canvas.SetLeft(halo, cx - 11);
        Canvas.SetTop(halo, cy - 11);
        c.Children.Add(halo);

        var moon = new AvPath
        {
            Data = Geometry.Parse("M 11,1 A 8,8 0 1 0 18.5,13.2 A 6.3,6.3 0 1 1 11,1 Z"),
            Fill = MoonBrush
        };
        Canvas.SetLeft(moon, cx - 9);
        Canvas.SetTop(moon, cy - 8.5);
        c.Children.Add(moon);

        if (showStars)
        {
            AddSparkle(c, cx + 8.5, cy - 7, 2.2);
            AddSparkle(c, cx + 11.5, cy - 1.5, 1.5);
        }
    }

    private static void AddSparkle(Canvas c, double cx, double cy, double r)
    {
        c.Children.Add(new AvPath
        {
            Data = Geometry.Parse($"M {cx},{cy - r} L {cx + r * 0.3},{cy - r * 0.3} L {cx + r},{cy} L {cx + r * 0.3},{cy + r * 0.3} L {cx},{cy + r} L {cx - r * 0.3},{cy + r * 0.3} L {cx - r},{cy} L {cx - r * 0.3},{cy - r * 0.3} Z"),
            Fill = MoonBrush
        });
    }

    private static void AddBackCloud(Canvas c, double left, double top)
    {
        var cloud = new AvPath
        {
            Data = Geometry.Parse("M 4,13 L 16,13 A 4,4 0 0 0 16.8,5.2 A 5.2,5.2 0 0 0 6.8,4.4 A 4,4 0 0 0 4,13 Z"),
            Fill = CloudDarkBrush,
            Opacity = 0.72
        };
        Canvas.SetLeft(cloud, left);
        Canvas.SetTop(cloud, top);
        c.Children.Add(cloud);
    }

    private static void AddCloud(Canvas c, double left, double top, bool isStormy)
    {
        var cloud = new AvPath
        {
            Data = Geometry.Parse("M 6,16 L 20.5,16 A 5,5 0 0 0 21.4,6.2 A 6.5,6.5 0 0 0 8.6,5.2 A 5,5 0 0 0 6,16 Z"),
            Fill = isStormy ? CloudDarkBrush : CloudMainBrush,
            Stroke = CloudStroke,
            StrokeThickness = 0.9
        };
        Canvas.SetLeft(cloud, left);
        Canvas.SetTop(cloud, top);
        c.Children.Add(cloud);
    }

    private static void AddRain(Canvas c, bool heavy)
    {
        double[] xs = heavy ? [10, 15.3, 20.6, 25.8] : [12, 18, 24];
        foreach (double x in xs)
        {
            c.Children.Add(new Line
            {
                StartPoint = new Point(x, 23.5),
                EndPoint = new Point(x - 1.8, heavy ? 31.2 : 28.8),
                Stroke = RainBrush,
                StrokeThickness = 2.1,
                StrokeLineCap = PenLineCap.Round
            });
        }
    }

    private static void AddFogLines(Canvas c)
    {
        double[] ys = [24.5, 28.5, 32.2];
        double[] x1s = [7, 10, 8.5];
        double[] x2s = [29, 27, 25.5];
        for (int i = 0; i < ys.Length; i++)
        {
            c.Children.Add(new Line
            {
                StartPoint = new Point(x1s[i], ys[i]),
                EndPoint = new Point(x2s[i], ys[i]),
                Stroke = FogBrush,
                StrokeThickness = 2.0,
                StrokeLineCap = PenLineCap.Round
            });
        }
    }

    private static void AddSnow(Canvas c)
    {
        foreach (var (x, y) in new[] { (11.5, 26.0), (18.0, 29.0), (24.5, 26.0) })
        {
            var dot = new Ellipse { Width = 3.2, Height = 3.2, Fill = SnowBrush };
            Canvas.SetLeft(dot, x - 1.6);
            Canvas.SetTop(dot, y - 1.6);
            c.Children.Add(dot);
        }
    }
}
