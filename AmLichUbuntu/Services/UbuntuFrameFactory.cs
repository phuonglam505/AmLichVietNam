using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using AmLichDesktop.Models;
using AvPath = Avalonia.Controls.Shapes.Path;

namespace AmLichUbuntu.Services;

/// <summary>
/// Builds all 15 modern &amp; traditional Vietnamese vector frame overlays in Avalonia UI,
/// dynamically adapting to Rectangular, Horizontal, Octagon Chamfer, and Circular Medallion shapes.
/// </summary>
public static class UbuntuFrameFactory
{
    public static bool IsClassicOrnate(WidgetFrameStyle style) => style is
        WidgetFrameStyle.ClassicDouble or
        WidgetFrameStyle.ClassicLongevity or
        WidgetFrameStyle.ClassicLotus or
        WidgetFrameStyle.ClassicDongSon or
        WidgetFrameStyle.ClassicBamboo or
        WidgetFrameStyle.ClassicImperial or
        WidgetFrameStyle.ClassicCloud or
        WidgetFrameStyle.ClassicCoin or
        WidgetFrameStyle.ClassicApricot or
        WidgetFrameStyle.ClassicScroll or
        WidgetFrameStyle.ClassicLacquered;

    public static Control? CreateOverlay(WidgetFrameStyle style, double outerRadius, IBrush accentBrush)
    {
        if (!IsClassicOrnate(style)) return null;

        var root = new Grid { IsHitTestVisible = false };
        root.Children.Add(new Border
        {
            Margin = new Thickness(4.5),
            CornerRadius = new CornerRadius(Math.Max(3, outerRadius - 4)),
            BorderBrush = accentBrush,
            BorderThickness = new Thickness(0.95),
            Opacity = 0.62,
            IsHitTestVisible = false
        });

        string cornerGeo = style switch
        {
            WidgetFrameStyle.ClassicLongevity =>
                "M 0,20 L 0,0 L 20,0 M 0,7.5 L 7.5,7.5 L 7.5,0 M 3.5,20 L 3.5,11.5 L 11.5,11.5 L 11.5,3.5 L 20,3.5",
            WidgetFrameStyle.ClassicLotus =>
                "M 2,2 C 10,2 15,7 16,16 C 7,15 2,10 2,2 Z M 2,2 C 9,1 16,1 22,4 C 15,6 10,6 2,2 M 2,2 C 1,9 1,16 4,22 C 6,15 6,10 2,2",
            WidgetFrameStyle.ClassicDongSon =>
                "M 0,16 L 0,0 L 16,0 M 8,3.2 A 4.8,4.8 0 1 1 7.99,3.2 Z M 8,5.7 A 2.3,2.3 0 1 1 7.99,5.7 Z M 14,4 L 18,4 M 4,14 L 4,18",
            WidgetFrameStyle.ClassicBamboo =>
                "M 1,1 L 12,12 M 5,5 C 11,2 17,2 22,5 C 16,6.5 11,6.5 5,5 Z M 5,5 C 2,11 2,17 5,22 C 6.5,16 6.5,11 5,5 Z",
            WidgetFrameStyle.ClassicImperial =>
                "M 0,18 L 0,8 L 8,0 L 18,0 M 0,13 L 13,0 M 3.5,18 L 3.5,11 L 11,3.5 L 18,3.5",
            WidgetFrameStyle.ClassicCloud =>
                "M 1,17 C 1,10 3,4 9,2 C 13,0.8 18,1 21,3.5 M 5,13 C 5,8.5 8.5,5 13,5 C 15.2,5 16.5,6.4 16,8",
            WidgetFrameStyle.ClassicCoin =>
                "M 8.5,2 A 6.5,6.5 0 1 1 8.49,2 Z M 6.3,6.3 L 10.7,6.3 L 10.7,10.7 L 6.3,10.7 Z M 15,8.5 L 21,8.5 M 8.5,15 L 8.5,21",
            WidgetFrameStyle.ClassicApricot =>
                "M 8,6.2 C 6.6,3.2 9.4,3.2 8,6.2 M 9.8,7.4 C 12.8,6.4 12.2,9.2 9.8,7.4 M 9.2,9.6 C 11.4,12.2 8.6,13.2 9.2,9.6 M 6.8,9.6 C 4.6,12.2 7.4,13.2 6.8,9.6 M 6.2,7.4 C 3.2,6.4 3.8,9.2 6.2,7.4 M 11.5,4.5 Q 16.5,2.5 22,4.5 M 4.5,11.5 Q 2.5,16.5 4.5,22",
            WidgetFrameStyle.ClassicScroll =>
                "M 2,18 L 2,5 C 2,2.5 4,1 6.5,1 C 8.5,1 9.8,2.4 9.5,4.2 M 18,2 L 5,2 M 5.5,18 L 5.5,9.5 C 5.5,7.2 7.2,5.5 9.5,5.5 L 18,5.5",
            WidgetFrameStyle.ClassicLacquered =>
                "M 0,18 L 0,0 L 18,0 M 8,2 L 14,8 L 8,14 L 2,8 Z M 8,4.8 L 11.2,8 L 8,11.2 L 4.8,8 Z",
            _ => "M 0,15 L 0,0 L 15,0 M 0,6 L 6,6 L 6,0 M 3.5,15 L 3.5,9.5 L 9.5,9.5 L 9.5,3.5 L 15,3.5"
        };

        var geo = Geometry.Parse(cornerGeo);
        var specs = new (HorizontalAlignment H, VerticalAlignment V, double Sx, double Sy, Thickness Margin)[]
        {
            (HorizontalAlignment.Left, VerticalAlignment.Top, 1, 1, new Thickness(6.5, 6.5, 0, 0)),
            (HorizontalAlignment.Right, VerticalAlignment.Top, -1, 1, new Thickness(0, 6.5, 6.5, 0)),
            (HorizontalAlignment.Left, VerticalAlignment.Bottom, 1, -1, new Thickness(6.5, 0, 0, 6.5)),
            (HorizontalAlignment.Right, VerticalAlignment.Bottom, -1, -1, new Thickness(0, 0, 6.5, 6.5))
        };

        foreach (var (h, v, sx, sy, margin) in specs)
        {
            var path = new AvPath
            {
                Data = geo,
                Stroke = accentBrush,
                StrokeThickness = 1.25,
                StrokeLineCap = PenLineCap.Round,
                StrokeJoin = PenLineJoin.Round,
                Opacity = 0.88,
                HorizontalAlignment = h,
                VerticalAlignment = v,
                Margin = margin,
                IsHitTestVisible = false
            };
            if (sx != 1 || sy != 1)
            {
                path.RenderTransformOrigin = RelativePoint.Center;
                path.RenderTransform = new ScaleTransform(sx, sy);
            }
            root.Children.Add(path);
        }

        string? topCrest = GetCenterCrestGeometry(style);
        if (!string.IsNullOrEmpty(topCrest))
            AddTopBottomCenterOrnaments(root, topCrest, accentBrush, 1.1, 2.4, 0.86);

        string? sideCrest = GetSideCrestGeometry(style);
        if (!string.IsNullOrEmpty(sideCrest))
            AddLeftRightCenterOrnaments(root, sideCrest, accentBrush, 1.05, 2.4, 0.74);

        return root;
    }

    public static Control? CreateOctagonOrnamentsOverlay(
        WidgetFrameStyle style,
        double w,
        double h,
        double chamfer,
        IBrush metallicBrush,
        IBrush subtleBrush,
        IBrush standardBorderBrush)
    {
        if (style == WidgetFrameStyle.Borderless) return null;

        var root = new Grid { Width = w, Height = h, IsHitTestVisible = false };

        if (style is WidgetFrameStyle.ModernGlass or WidgetFrameStyle.SharpMinimal)
        {
            root.Children.Add(new AvPath
            {
                Data = BuildOctagonGeometry(0.8, 0.8, Math.Max(40, w - 1.6), Math.Max(40, h - 1.6), chamfer),
                Stroke = standardBorderBrush,
                StrokeThickness = style == WidgetFrameStyle.SharpMinimal ? 1.5 : 1.15,
                StrokeJoin = PenLineJoin.Miter
            });
            return root;
        }

        if (style == WidgetFrameStyle.GoldGlow)
        {
            root.Children.Add(new AvPath
            {
                Data = BuildOctagonGeometry(1.2, 1.2, Math.Max(40, w - 2.4), Math.Max(40, h - 2.4), chamfer - 0.6),
                Stroke = metallicBrush,
                StrokeThickness = 2.3,
                StrokeJoin = PenLineJoin.Miter
            });
            root.Children.Add(new AvPath
            {
                Data = BuildOctagonGeometry(4.2, 4.2, Math.Max(36, w - 8.4), Math.Max(36, h - 8.4), Math.Max(8, chamfer - 2.2)),
                Stroke = subtleBrush,
                StrokeThickness = 1.0,
                StrokeJoin = PenLineJoin.Miter
            });
            return root;
        }

        // All 11 Classic Vietnamese Ornate Frames adapted onto 8-sided Octagon
        root.Children.Add(new AvPath
        {
            Data = BuildOctagonGeometry(1.1, 1.1, Math.Max(40, w - 2.2), Math.Max(40, h - 2.2), chamfer - 0.6),
            Stroke = metallicBrush,
            StrokeThickness = style is WidgetFrameStyle.ClassicLongevity or WidgetFrameStyle.ClassicLacquered ? 2.2 : 1.9,
            StrokeJoin = PenLineJoin.Miter
        });
        root.Children.Add(new AvPath
        {
            Data = BuildOctagonGeometry(5.6, 5.6, Math.Max(36, w - 11.2), Math.Max(36, h - 11.2), Math.Max(8, chamfer - 3.2)),
            Stroke = subtleBrush,
            StrokeThickness = 1.0,
            StrokeJoin = PenLineJoin.Miter
        });

        string? topCrest = GetCenterCrestGeometry(style);
        if (!string.IsNullOrEmpty(topCrest))
            AddTopBottomCenterOrnaments(root, topCrest, metallicBrush, 1.1, 2.2, 0.90);

        string? sideCrest = GetSideCrestGeometry(style);
        if (!string.IsNullOrEmpty(sideCrest))
            AddLeftRightCenterOrnaments(root, sideCrest, metallicBrush, 1.05, 2.2, 0.78);

        var bevelCanvas = new Canvas { Width = w, Height = h, IsHitTestVisible = false };
        double mid = chamfer * 0.52;
        Point[] bevelPoints = [new(mid, mid), new(w - mid, mid), new(mid, h - mid), new(w - mid, h - mid)];
        foreach (var pt in bevelPoints)
        {
            var stud = new AvPath
            {
                Data = Geometry.Parse("M 4,0 L 8,4 L 4,8 L 0,4 Z"),
                Stroke = metallicBrush,
                Fill = subtleBrush,
                StrokeThickness = 1.0,
                Opacity = 0.9
            };
            Canvas.SetLeft(stud, pt.X - 4);
            Canvas.SetTop(stud, pt.Y - 4);
            bevelCanvas.Children.Add(stud);
        }
        root.Children.Add(bevelCanvas);
        return root;
    }

    public static Control? CreateCircularOrnamentsOverlay(
        WidgetFrameStyle style,
        double diameter,
        IBrush metallicBrush,
        IBrush subtleBrush,
        IBrush standardBorderBrush)
    {
        if (style == WidgetFrameStyle.Borderless) return null;

        double r = diameter / 2.0;
        var root = new Grid { Width = diameter, Height = diameter, IsHitTestVisible = false };
        var canvas = new Canvas { Width = diameter, Height = diameter, IsHitTestVisible = false };
        root.Children.Add(canvas);

        if (style is WidgetFrameStyle.ModernGlass or WidgetFrameStyle.SharpMinimal)
        {
            AddRing(canvas, diameter - 2.0, 1.0, standardBorderBrush, style == WidgetFrameStyle.SharpMinimal ? 1.6 : 1.15);
            return root;
        }

        if (style == WidgetFrameStyle.GoldGlow)
        {
            AddRing(canvas, diameter - 2.6, 1.3, metallicBrush, 2.5);
            AddRing(canvas, diameter - 10.0, 5.0, subtleBrush, 1.1);
            return root;
        }

        // All 11 Classic Vietnamese Ornate Frames rendered concentrically on the Circular Medallion
        AddRing(canvas, diameter - 2.4, 1.2, metallicBrush, 2.3);
        AddRing(canvas, diameter - 15.0, 7.5, subtleBrush, 1.0);

        if (style is WidgetFrameStyle.ClassicLongevity or WidgetFrameStyle.ClassicLacquered or WidgetFrameStyle.ClassicDongSon)
            AddRing(canvas, diameter - 21.0, 10.5, subtleBrush, 0.65);

        int tickCount = style switch
        {
            WidgetFrameStyle.ClassicDongSon => 24,
            WidgetFrameStyle.ClassicLacquered => 16,
            WidgetFrameStyle.ClassicCoin => 8,
            _ => 12
        };

        for (int i = 0; i < tickCount; i++)
        {
            double rad = i * (Math.PI * 2.0 / tickCount);
            bool cardinal = (i * 4) % tickCount == 0;

            if (style == WidgetFrameStyle.ClassicDongSon)
            {
                double rOuter = r - 3.5;
                double rInner = r - (cardinal ? 12.0 : 8.5);
                double spread = Math.PI / tickCount * 0.65;
                var tooth = new Polyline
                {
                    Points =
                    [
                        new Point(r + Math.Cos(rad - spread) * rOuter, r + Math.Sin(rad - spread) * rOuter),
                        new Point(r + Math.Cos(rad) * rInner, r + Math.Sin(rad) * rInner),
                        new Point(r + Math.Cos(rad + spread) * rOuter, r + Math.Sin(rad + spread) * rOuter)
                    ],
                    Stroke = metallicBrush,
                    StrokeThickness = cardinal ? 1.35 : 0.9,
                    Opacity = cardinal ? 0.92 : 0.68
                };
                canvas.Children.Add(tooth);
            }
            else if (style == WidgetFrameStyle.ClassicLacquered)
            {
                double rm = r - 5.2;
                double cx = r + Math.Cos(rad) * rm;
                double cy = r + Math.Sin(rad) * rm;
                double d = cardinal ? 4.0 : 2.6;
                var dia = new Polygon
                {
                    Points = [new Point(cx, cy - d), new Point(cx + d, cy), new Point(cx, cy + d), new Point(cx - d, cy)],
                    Stroke = metallicBrush,
                    Fill = cardinal ? metallicBrush : subtleBrush,
                    StrokeThickness = 0.85,
                    Opacity = cardinal ? 0.92 : 0.7
                };
                canvas.Children.Add(dia);
            }
            else if (style == WidgetFrameStyle.ClassicCoin && cardinal)
            {
                double rm = r - 7.5;
                double cx = r + Math.Cos(rad) * rm;
                double cy = r + Math.Sin(rad) * rm;
                var coin = new Ellipse { Width = 10, Height = 10, Stroke = metallicBrush, StrokeThickness = 1.2 };
                Canvas.SetLeft(coin, cx - 5);
                Canvas.SetTop(coin, cy - 5);
                canvas.Children.Add(coin);
                var hole = new Rectangle { Width = 3.6, Height = 3.6, Stroke = metallicBrush, StrokeThickness = 0.9 };
                Canvas.SetLeft(hole, cx - 1.8);
                Canvas.SetTop(hole, cy - 1.8);
                canvas.Children.Add(hole);
            }
            else
            {
                double rOuter = r - 7.5;
                double rInner = rOuter - (cardinal ? 7.5 : 4.2);
                canvas.Children.Add(new Line
                {
                    StartPoint = new Point(r + Math.Cos(rad) * rInner, r + Math.Sin(rad) * rInner),
                    EndPoint = new Point(r + Math.Cos(rad) * rOuter, r + Math.Sin(rad) * rOuter),
                    Stroke = metallicBrush,
                    StrokeThickness = cardinal ? 1.8 : 1.0,
                    StrokeLineCap = PenLineCap.Round,
                    Opacity = cardinal ? 0.92 : 0.56
                });
            }
        }

        string? crest = GetCenterCrestGeometry(style);
        if (!string.IsNullOrEmpty(crest))
            AddTopBottomCenterOrnaments(root, crest, metallicBrush, 1.05, 5.5, 0.88);

        return root;
    }

    public static StreamGeometry BuildOctagonGeometry(double x, double y, double w, double h, double c)
    {
        double cut = Math.Min(c, Math.Min(w, h) * 0.28);
        var geo = new StreamGeometry();
        using var ctx = geo.Open();
        ctx.BeginFigure(new Point(x + cut, y), isFilled: true);
        ctx.LineTo(new Point(x + w - cut, y));
        ctx.LineTo(new Point(x + w, y + cut));
        ctx.LineTo(new Point(x + w, y + h - cut));
        ctx.LineTo(new Point(x + w - cut, y + h));
        ctx.LineTo(new Point(x + cut, y + h));
        ctx.LineTo(new Point(x, y + h - cut));
        ctx.LineTo(new Point(x, y + cut));
        ctx.EndFigure(isClosed: true);
        return geo;
    }

    private static void AddRing(Canvas canvas, double size, double offset, IBrush stroke, double thickness)
    {
        var ring = new Ellipse { Width = size, Height = size, Stroke = stroke, StrokeThickness = thickness };
        Canvas.SetLeft(ring, offset);
        Canvas.SetTop(ring, offset);
        canvas.Children.Add(ring);
    }

    private static void AddTopBottomCenterOrnaments(Grid root, string geoData, IBrush brush, double thickness, double inset, double opacity)
    {
        var geo = Geometry.Parse(geoData);
        var top = new AvPath
        {
            Data = geo, Stroke = brush, StrokeThickness = thickness, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
            Opacity = opacity, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, inset, 0, 0), IsHitTestVisible = false
        };
        root.Children.Add(top);

        var bottom = new AvPath
        {
            Data = geo, Stroke = brush, StrokeThickness = thickness, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
            Opacity = opacity, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, inset), IsHitTestVisible = false,
            RenderTransformOrigin = RelativePoint.Center, RenderTransform = new ScaleTransform(1, -1)
        };
        root.Children.Add(bottom);
    }

    private static void AddLeftRightCenterOrnaments(Grid root, string geoData, IBrush brush, double thickness, double inset, double opacity)
    {
        var geo = Geometry.Parse(geoData);
        var left = new AvPath
        {
            Data = geo, Stroke = brush, StrokeThickness = thickness, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
            Opacity = opacity, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(inset, 0, 0, 0), IsHitTestVisible = false
        };
        root.Children.Add(left);

        var right = new AvPath
        {
            Data = geo, Stroke = brush, StrokeThickness = thickness, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
            Opacity = opacity, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, inset, 0), IsHitTestVisible = false,
            RenderTransformOrigin = RelativePoint.Center, RenderTransform = new ScaleTransform(-1, 1)
        };
        root.Children.Add(right);
    }

    private static string? GetCenterCrestGeometry(WidgetFrameStyle style) => style switch
    {
        WidgetFrameStyle.ClassicLongevity => "M 0,4 L 6,4 L 10,0.5 L 14,4 L 20,4 M 10,0.5 L 14,4 L 10,7.5 L 6,4 Z M 8.5,4 L 10,2.5 L 11.5,4 L 10,5.5 Z",
        WidgetFrameStyle.ClassicLotus => "M 14,1 C 11.5,3.5 11.5,6.5 14,8 C 16.5,6.5 16.5,3.5 14,1 Z M 14,7.5 C 10,7 7.5,5 6,2.5 C 9.5,3 12,4.8 14,7.5 M 14,7.5 C 18,7 20.5,5 22,2.5 C 18.5,3 16,4.8 14,7.5",
        WidgetFrameStyle.ClassicDongSon => "M 0,5.5 L 3.5,1.5 L 7,5.5 L 10.5,1.5 L 14,5.5 M 22,0.8 L 22,7.2 M 18.8,4 L 25.2,4 M 19.8,1.8 L 24.2,6.2 M 24.2,1.8 L 19.8,6.2 M 30,5.5 L 33.5,1.5 L 37,5.5 L 40.5,1.5 L 44,5.5",
        WidgetFrameStyle.ClassicBamboo => "M 0,3.5 L 9,3.5 M 11,1 L 11,6 M 13.5,1 L 13.5,6 M 15.5,3.5 L 24.5,3.5",
        WidgetFrameStyle.ClassicImperial => "M 0,5.5 C 3,5.5 4.5,3 6.5,2 C 8.5,1 10.5,3 10.5,4.5 M 10.5,4.5 L 14,1.2 L 17.5,4.5 M 28,5.5 C 25,5.5 23.5,3 21.5,2 C 19.5,1 17.5,3 17.5,4.5",
        WidgetFrameStyle.ClassicCloud => "M 0,6 C 3,6 4.5,3 7.5,3 C 10,3 11.5,5 14,5 C 16.5,5 18,3 20.5,3 C 23.5,3 25,6 28,6 M 9,3 C 10.5,0.8 13,0.5 14,2.2 C 15,0.5 17.5,0.8 19,3",
        WidgetFrameStyle.ClassicCoin => "M 7,1 A 3.5,3.5 0 1 1 6.99,1 Z M 5.8,3.3 L 8.2,3.3 L 8.2,5.7 L 5.8,5.7 Z M 16,1 A 3.5,3.5 0 1 1 15.99,1 Z M 14.8,3.3 L 17.2,3.3 L 17.2,5.7 L 14.8,5.7 Z M 25,1 A 3.5,3.5 0 1 1 24.99,1 Z M 23.8,3.3 L 26.2,3.3 L 26.2,5.7 L 23.8,5.7 Z",
        WidgetFrameStyle.ClassicApricot => "M 0,4.5 Q 6,2.5 11,4.5 M 19,4.5 Q 24,2.5 30,4.5 M 15,2.2 A 1.4,1.4 0 1 1 14.99,2.2 Z M 13,4.2 A 1.4,1.4 0 1 1 12.99,4.2 Z M 17,4.2 A 1.4,1.4 0 1 1 16.99,4.2 Z M 14,6.0 A 1.4,1.4 0 1 1 13.99,6.0 Z M 16,6.0 A 1.4,1.4 0 1 1 15.99,6.0 Z",
        WidgetFrameStyle.ClassicScroll => "M 0,5.5 C 4,5.5 5,1.5 9,1.5 L 21,1.5 C 25,1.5 26,5.5 30,5.5 M 8,4.5 L 22,4.5 M 15,0.5 L 15,6.2",
        WidgetFrameStyle.ClassicLacquered => "M 0,4 L 4,1.2 L 8,4 L 4,6.8 Z M 10,4 L 15,0.8 L 20,4 L 15,7.2 Z M 22,4 L 26,1.2 L 30,4 L 26,6.8 Z",
        WidgetFrameStyle.ClassicDouble => "M 0,5 L 5,5 L 5,1 L 11,1 L 11,5 L 17,5 L 17,1 L 23,1 L 23,5 L 28,5",
        _ => null
    };

    private static string? GetSideCrestGeometry(WidgetFrameStyle style) => style switch
    {
        WidgetFrameStyle.ClassicBamboo => "M 3.5,0 L 3.5,9 M 1,11 L 6,11 M 1,13.5 L 6,13.5 M 3.5,15.5 L 3.5,24.5",
        WidgetFrameStyle.ClassicImperial => "M 3,0 L 3,7 L 0.5,10.5 L 3,14 L 3,21 M 3,7 L 5.5,10.5 L 3,14",
        WidgetFrameStyle.ClassicScroll => "M 3,0 C 1,2 1,5 3,7 L 3,17 C 1,19 1,22 3,24 M 5.5,5 L 5.5,19",
        WidgetFrameStyle.ClassicLacquered => "M 3.5,0 L 6,5 L 3.5,10 L 1,5 Z M 3.5,12 L 6,17 L 3.5,22 L 1,17 Z",
        _ => null
    };
}
