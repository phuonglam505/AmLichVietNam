using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using AmLichDesktop.Models;
using WpfPath = System.Windows.Shapes.Path;
using WpfHorizontalAlignment = System.Windows.HorizontalAlignment;

namespace AmLichDesktop.Services;

/// <summary>
/// Builds crisp, DPI-independent WPF vector frame overlays for traditional Vietnamese
/// classic frame styles (Cổ điển, Chữ Thọ, Hoa Sen, Trống Đồng, Trúc Lâm, Cung Đình).
/// All strokes bind dynamically to AccentGoldBrush so they adapt instantaneously to
/// every theme and TextOpacity setting.
/// </summary>
public static class ClassicFrameFactory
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

    public static UIElement? CreateOverlay(WidgetFrameStyle style, double outerRadius)
    {
        return style switch
        {
            WidgetFrameStyle.ClassicDouble => BuildClassicDouble(outerRadius),
            WidgetFrameStyle.ClassicLongevity => BuildClassicLongevity(outerRadius),
            WidgetFrameStyle.ClassicLotus => BuildClassicLotus(outerRadius),
            WidgetFrameStyle.ClassicDongSon => BuildClassicDongSon(outerRadius),
            WidgetFrameStyle.ClassicBamboo => BuildClassicBamboo(outerRadius),
            WidgetFrameStyle.ClassicImperial => BuildClassicImperial(outerRadius),
            WidgetFrameStyle.ClassicCloud => BuildClassicCloud(outerRadius),
            WidgetFrameStyle.ClassicCoin => BuildClassicCoin(outerRadius),
            WidgetFrameStyle.ClassicApricot => BuildClassicApricot(outerRadius),
            WidgetFrameStyle.ClassicScroll => BuildClassicScroll(outerRadius),
            WidgetFrameStyle.ClassicLacquered => BuildClassicLacquered(outerRadius),
            _ => null
        };
    }

    // 1. Cổ điển (Hồi văn truyền thống)
    private static Grid BuildClassicDouble(double outerRadius)
    {
        var root = CreateRoot();
        root.Children.Add(CreateInnerBorder(4.5, Math.Max(4, outerRadius - 4), 0.9, 0.62));

        const string cornerGeo = "M 0,15 L 0,0 L 15,0 M 0,6 L 6,6 L 6,0 M 3.5,15 L 3.5,9.5 L 9.5,9.5 L 9.5,3.5 L 15,3.5";
        AddFourCorners(root, cornerGeo, 1.35, 7, 0.88);
        return root;
    }

    // 2. Chữ Thọ (Hoành phi sơn son thếp vàng)
    private static Grid BuildClassicLongevity(double outerRadius)
    {
        var root = CreateRoot();
        root.Children.Add(CreateInnerBorder(5.0, Math.Max(3, outerRadius - 4), 1.05, 0.72));
        root.Children.Add(CreateInnerBorder(8.0, Math.Max(2, outerRadius - 6), 0.55, 0.34));

        // Stepped temple plaque corner fretwork + inner diamond stud
        const string cornerGeo =
            "M 0,20 L 0,0 L 20,0 " +
            "M 0,7.5 L 7.5,7.5 L 7.5,0 " +
            "M 3.5,20 L 3.5,11.5 L 11.5,11.5 L 11.5,3.5 L 20,3.5 " +
            "M 14.5,0 L 14.5,7.5 L 11.5,7.5 " +
            "M 0,14.5 L 7.5,14.5 L 7.5,11.5";
        AddFourCorners(root, cornerGeo, 1.3, 6.5, 0.90);

        // Top & bottom center Longevity diamond lattice crest
        const string crestGeo =
            "M 0,4 L 6,4 L 10,0.5 L 14,4 L 20,4 " +
            "M 10,0.5 L 14,4 L 10,7.5 L 6,4 Z " +
            "M 8.5,4 L 10,2.5 L 11.5,4 L 10,5.5 Z";
        AddTopBottomCenterOrnaments(root, crestGeo, 1.15, 2.5, 0.88);
        return root;
    }

    // 3. Hoa Sen (Liên hoa thanh tao)
    private static Grid BuildClassicLotus(double outerRadius)
    {
        var root = CreateRoot();
        root.Children.Add(CreateInnerBorder(4.5, Math.Max(6, outerRadius - 4), 0.85, 0.58));

        // Graceful 3-petal lotus blossom blooming inward from each corner
        const string lotusCornerGeo =
            "M 2,2 C 10,2 15,7 16,16 C 7,15 2,10 2,2 Z " +
            "M 2,2 C 9,1 16,1 22,4 C 15,6 10,6 2,2 " +
            "M 2,2 C 1,9 1,16 4,22 C 6,15 6,10 2,2 " +
            "M 10,10 Q 13,13 15,15";
        AddFourCorners(root, lotusCornerGeo, 1.15, 7, 0.86);

        // Delicate 3-petal miniature lotus crest at top & bottom center
        const string lotusCrestGeo =
            "M 14,1 C 11.5,3.5 11.5,6.5 14,8 C 16.5,6.5 16.5,3.5 14,1 Z " +
            "M 14,7.5 C 10,7 7.5,5 6,2.5 C 9.5,3 12,4.8 14,7.5 " +
            "M 14,7.5 C 18,7 20.5,5 22,2.5 C 18.5,3 16,4.8 14,7.5 " +
            "M 0,5.5 Q 3.5,4.5 6.5,5.8 M 28,5.5 Q 24.5,4.5 21.5,5.8";
        AddTopBottomCenterOrnaments(root, lotusCrestGeo, 1.1, 2.5, 0.85);
        return root;
    }

    // 4. Trống Đồng (Đông Sơn Lạc Việt)
    private static Grid BuildClassicDongSon(double outerRadius)
    {
        var root = CreateRoot();
        root.Children.Add(CreateInnerBorder(5.5, Math.Max(3, outerRadius - 4), 0.95, 0.68));

        // Concentric Dong Son drum circle + corner bracket rays
        const string drumCornerGeo =
            "M 0,16 L 0,0 L 16,0 " +
            "M 8,3.2 A 4.8,4.8 0 1 1 7.99,3.2 Z " +
            "M 8,5.7 A 2.3,2.3 0 1 1 7.99,5.7 Z " +
            "M 14,4 L 18,4 M 4,14 L 4,18 M 12.2,12.2 L 15.2,15.2";
        AddFourCorners(root, drumCornerGeo, 1.2, 6.5, 0.88);

        // Sawtooth Dong Son border teeth flanking a miniature 8-ray Lac Viet sun star
        const string sunBandGeo =
            "M 0,5.5 L 3.5,1.5 L 7,5.5 L 10.5,1.5 L 14,5.5 " +
            "M 22,0.8 L 22,7.2 M 18.8,4 L 25.2,4 M 19.8,1.8 L 24.2,6.2 M 24.2,1.8 L 19.8,6.2 " +
            "M 30,5.5 L 33.5,1.5 L 37,5.5 L 40.5,1.5 L 44,5.5";
        AddTopBottomCenterOrnaments(root, sunBandGeo, 1.1, 2.5, 0.86);
        return root;
    }

    // 5. Trúc Lâm (Thư pháp thủy mặc)
    private static Grid BuildClassicBamboo(double outerRadius)
    {
        var root = CreateRoot();
        root.Children.Add(CreateInnerBorder(4.5, Math.Max(4, outerRadius - 4), 0.75, 0.50));

        // Graceful bamboo twig with 3 slender pointed leaves fanning from each corner
        const string bambooCornerGeo =
            "M 1,1 L 12,12 " +
            "M 5,5 C 11,2 17,2 22,5 C 16,6.5 11,6.5 5,5 Z " +
            "M 5,5 C 2,11 2,17 5,22 C 6.5,16 6.5,11 5,5 Z " +
            "M 9,9 C 14,9.5 18,12 20,16.5 C 15.5,15.5 12,13 9,9 Z";
        AddFourCorners(root, bambooCornerGeo, 1.1, 6.5, 0.86);

        // Bamboo node joint rings on top & bottom center
        const string bambooNodeGeo = "M 0,3.5 L 9,3.5 M 11,1 L 11,6 M 13.5,1 L 13.5,6 M 15.5,3.5 L 24.5,3.5";
        AddTopBottomCenterOrnaments(root, bambooNodeGeo, 1.2, 3.0, 0.82);

        // Bamboo node joint rings on left & right midpoints
        const string verticalNodeGeo = "M 3.5,0 L 3.5,9 M 1,11 L 6,11 M 1,13.5 L 6,13.5 M 3.5,15.5 L 3.5,24.5";
        AddLeftRightCenterOrnaments(root, verticalNodeGeo, 1.2, 2.5, 0.75);
        return root;
    }

    // 6. Cung Đình (Kinh thành Huế — góc vát & vân khánh)
    private static Grid BuildClassicImperial(double outerRadius)
    {
        var root = CreateRoot();
        root.Children.Add(CreateInnerBorder(5.0, Math.Max(2, outerRadius - 3), 1.0, 0.68));

        // Hue Palace octagonal beveled corner cut-in + curled cloud scroll (vân khánh)
        const string imperialCornerGeo =
            "M 0,18 L 0,8 L 8,0 L 18,0 " +
            "M 0,13 L 13,0 " +
            "M 3.5,18 L 3.5,11 L 11,3.5 L 18,3.5 " +
            "M 9,15 C 11,15 12.5,13.5 12.5,12 C 12.5,10.5 11.2,9.8 10.2,10.5 " +
            "M 15,9 C 15,11 13.5,12.5 12,12.5";
        AddFourCorners(root, imperialCornerGeo, 1.25, 6.5, 0.90);

        // Imperial top & bottom ridge cloud scroll
        const string imperialCrestGeo =
            "M 0,5.5 C 3,5.5 4.5,3 6.5,2 C 8.5,1 10.5,3 10.5,4.5 " +
            "M 10.5,4.5 L 14,1.2 L 17.5,4.5 " +
            "M 28,5.5 C 25,5.5 23.5,3 21.5,2 C 19.5,1 17.5,3 17.5,4.5";
        AddTopBottomCenterOrnaments(root, imperialCrestGeo, 1.18, 2.5, 0.88);

        // Subtle left & right vertical palace accents
        const string sideAccentGeo = "M 3,0 L 3,7 L 0.5,10.5 L 3,14 L 3,21 M 3,7 L 5.5,10.5 L 3,14";
        AddLeftRightCenterOrnaments(root, sideAccentGeo, 1.1, 2.5, 0.72);
        return root;
    }

    // 7. Mây Trời (Tường vân uốn lượn)
    private static Grid BuildClassicCloud(double outerRadius)
    {
        var root = CreateRoot();
        root.Children.Add(CreateInnerBorder(4.5, Math.Max(6, outerRadius - 4), 0.85, 0.56));

        // Swirling auspicious cloud curl (Tường vân) at all 4 corners
        const string cloudCornerGeo =
            "M 1,17 C 1,10 3,4 9,2 C 13,0.8 18,1 21,3.5 C 18,4 16,5.5 14,5 " +
            "M 5,13 C 5,8.5 8.5,5 13,5 C 15.2,5 16.5,6.4 16,8 C 15.5,9.3 13.8,9.5 13,8.5 " +
            "M 8,16 C 8,12 11,9.5 14.5,9.5 " +
            "M 2,19 C 4,17 6,16.5 8,17.5";
        AddFourCorners(root, cloudCornerGeo, 1.2, 6.5, 0.88);

        // Symmetrical floating cloud ribbon at top & bottom center
        const string cloudRibbonGeo =
            "M 0,6 C 3,6 4.5,3 7.5,3 C 10,3 11.5,5 14,5 C 16.5,5 18,3 20.5,3 C 23.5,3 25,6 28,6 " +
            "M 9,3 C 10.5,0.8 13,0.5 14,2.2 C 15,0.5 17.5,0.8 19,3";
        AddTopBottomCenterOrnaments(root, cloudRibbonGeo, 1.15, 2.5, 0.85);
        return root;
    }

    // 8. Kim Tiền (Đồng tiền cổ tài lộc)
    private static Grid BuildClassicCoin(double outerRadius)
    {
        var root = CreateRoot();
        root.Children.Add(CreateInnerBorder(5.0, Math.Max(3, outerRadius - 4), 1.0, 0.68));

        // Ancient Vietnamese round coin with square center hole + auspicious corner link
        const string coinCornerGeo =
            "M 8.5,2 A 6.5,6.5 0 1 1 8.49,2 Z " +
            "M 6.3,6.3 L 10.7,6.3 L 10.7,10.7 L 6.3,10.7 Z " +
            "M 15,8.5 L 21,8.5 M 8.5,15 L 8.5,21 " +
            "M 14.5,3.5 L 18.5,3.5 M 3.5,14.5 L 3.5,18.5";
        AddFourCorners(root, coinCornerGeo, 1.2, 6.5, 0.90);

        // Interlocking triple-coin prosperity emblem at top & bottom center
        const string tripleCoinGeo =
            "M 7,1 A 3.5,3.5 0 1 1 6.99,1 Z M 5.8,3.3 L 8.2,3.3 L 8.2,5.7 L 5.8,5.7 Z " +
            "M 16,1 A 3.5,3.5 0 1 1 15.99,1 Z M 14.8,3.3 L 17.2,3.3 L 17.2,5.7 L 14.8,5.7 Z " +
            "M 25,1 A 3.5,3.5 0 1 1 24.99,1 Z M 23.8,3.3 L 26.2,3.3 L 26.2,5.7 L 23.8,5.7 Z " +
            "M 10.5,4.5 L 12.5,4.5 M 19.5,4.5 L 21.5,4.5";
        AddTopBottomCenterOrnaments(root, tripleCoinGeo, 1.05, 2.2, 0.88);
        return root;
    }

    // 9. Hoa Mai (Mai vàng ngày Tết)
    private static Grid BuildClassicApricot(double outerRadius)
    {
        var root = CreateRoot();
        root.Children.Add(CreateInnerBorder(4.5, Math.Max(5, outerRadius - 4), 0.85, 0.56));

        // 5-petal Vietnamese Tet apricot blossom + curved twig & tiny spring bud at 4 corners
        const string maiCornerGeo =
            "M 8,6.2 C 6.6,3.2 9.4,3.2 8,6.2 " +
            "M 9.8,7.4 C 12.8,6.4 12.2,9.2 9.8,7.4 " +
            "M 9.2,9.6 C 11.4,12.2 8.6,13.2 9.2,9.6 " +
            "M 6.8,9.6 C 4.6,12.2 7.4,13.2 6.8,9.6 " +
            "M 6.2,7.4 C 3.2,6.4 3.8,9.2 6.2,7.4 " +
            "M 8,7.2 A 1.0,1.0 0 1 1 7.99,7.2 Z " +
            "M 11.5,4.5 Q 16.5,2.5 22,4.5 M 4.5,11.5 Q 2.5,16.5 4.5,22 " +
            "M 17.5,2.2 A 1.3,1.3 0 1 1 17.49,2.2 Z M 2.2,17.5 A 1.3,1.3 0 1 1 2.19,17.5 Z";
        AddFourCorners(root, maiCornerGeo, 1.1, 6.5, 0.88);

        // Delicate spring blossom & twig crest at top & bottom center
        const string maiSprigGeo =
            "M 0,4.5 Q 6,2.5 11,4.5 M 19,4.5 Q 24,2.5 30,4.5 " +
            "M 15,2.2 A 1.4,1.4 0 1 1 14.99,2.2 Z " +
            "M 13,4.2 A 1.4,1.4 0 1 1 12.99,4.2 Z " +
            "M 17,4.2 A 1.4,1.4 0 1 1 16.99,4.2 Z " +
            "M 14,6.0 A 1.4,1.4 0 1 1 13.99,6.0 Z " +
            "M 16,6.0 A 1.4,1.4 0 1 1 15.99,6.0 Z";
        AddTopBottomCenterOrnaments(root, maiSprigGeo, 1.0, 2.2, 0.86);
        return root;
    }

    // 10. Cuốn Thư (Hoành phi thư pháp)
    private static Grid BuildClassicScroll(double outerRadius)
    {
        var root = CreateRoot();
        root.Children.Add(CreateInnerBorder(5.0, Math.Max(4, outerRadius - 4), 0.95, 0.65));

        // Rolled calligraphy scroll curls + classic double ribbon bracket at 4 corners
        const string scrollCornerGeo =
            "M 2,18 L 2,5 C 2,2.5 4,1 6.5,1 C 8.5,1 9.8,2.4 9.5,4.2 C 9.2,5.6 7.5,6.2 6.5,5.2 " +
            "M 18,2 L 5,2 " +
            "M 5.5,18 L 5.5,9.5 C 5.5,7.2 7.2,5.5 9.5,5.5 L 18,5.5 " +
            "M 13,1 L 13,5.5 M 1,13 L 5.5,13";
        AddFourCorners(root, scrollCornerGeo, 1.2, 6.5, 0.90);

        // Ornamental scroll arch crest at top & bottom center
        const string scrollCrestGeo =
            "M 0,5.5 C 4,5.5 5,1.5 9,1.5 L 21,1.5 C 25,1.5 26,5.5 30,5.5 " +
            "M 8,4.5 L 22,4.5 M 15,0.5 L 15,6.2";
        AddTopBottomCenterOrnaments(root, scrollCrestGeo, 1.15, 2.5, 0.86);

        // Vertical scroll handles on left & right midpoints
        const string scrollSideGeo = "M 3,0 C 1,2 1,5 3,7 L 3,17 C 1,19 1,22 3,24 M 5.5,5 L 5.5,19";
        AddLeftRightCenterOrnaments(root, scrollSideGeo, 1.1, 2.5, 0.72);
        return root;
    }

    // 11. Sơn Mài (Khảm trai hình thoi cổ điển)
    private static Grid BuildClassicLacquered(double outerRadius)
    {
        var root = CreateRoot();
        root.Children.Add(CreateInnerBorder(5.0, Math.Max(3, outerRadius - 4), 1.05, 0.72));
        root.Children.Add(CreateInnerBorder(7.5, Math.Max(2, outerRadius - 6), 0.5, 0.36));

        // Mother-of-pearl diamond mosaic inlay + star accent at 4 corners
        const string lacquerCornerGeo =
            "M 0,18 L 0,0 L 18,0 " +
            "M 8,2 L 14,8 L 8,14 L 2,8 Z " +
            "M 8,4.8 L 11.2,8 L 8,11.2 L 4.8,8 Z " +
            "M 14,8 L 20,8 M 8,14 L 8,20";
        AddFourCorners(root, lacquerCornerGeo, 1.18, 6.5, 0.90);

        // Faceted diamond-chain inlay at top & bottom center
        const string diamondChainGeo =
            "M 0,4 L 4,1.2 L 8,4 L 4,6.8 Z " +
            "M 10,4 L 15,0.8 L 20,4 L 15,7.2 Z " +
            "M 22,4 L 26,1.2 L 30,4 L 26,6.8 Z " +
            "M 8,4 L 10,4 M 20,4 L 22,4";
        AddTopBottomCenterOrnaments(root, diamondChainGeo, 1.1, 2.4, 0.88);

        // Vertical mother-of-pearl diamond studs on left & right midpoints
        const string sideDiamondGeo = "M 3.5,0 L 6,5 L 3.5,10 L 1,5 Z M 3.5,12 L 6,17 L 3.5,22 L 1,17 Z";
        AddLeftRightCenterOrnaments(root, sideDiamondGeo, 1.05, 2.2, 0.74);
        return root;
    }

    // --- Shared Vector Helpers ---

    private static Grid CreateRoot() => new() { IsHitTestVisible = false };

    private static Border CreateInnerBorder(double margin, double cornerRadius, double thickness, double opacity)
    {
        var border = new Border
        {
            Margin = new Thickness(margin),
            CornerRadius = new CornerRadius(cornerRadius),
            BorderThickness = new Thickness(thickness),
            Opacity = opacity,
            IsHitTestVisible = false
        };
        border.SetResourceReference(Border.BorderBrushProperty, "FrameMetallicBrush");
        return border;
    }

    private static WpfPath CreatePath(string geometryData, double strokeThickness, double opacity)
    {
        var geo = Geometry.Parse(geometryData);
        geo.Freeze();
        var path = new WpfPath
        {
            Data = geo,
            StrokeThickness = strokeThickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Opacity = opacity,
            IsHitTestVisible = false
        };
        path.SetResourceReference(Shape.StrokeProperty, "FrameMetallicBrush");
        return path;
    }

    private static void AddFourCorners(Grid root, string geometryData, double strokeThickness, double inset, double opacity)
    {
        var specs = new (WpfHorizontalAlignment H, VerticalAlignment V, double Sx, double Sy, Thickness Margin)[]
        {
            (WpfHorizontalAlignment.Left, VerticalAlignment.Top, 1, 1, new Thickness(inset, inset, 0, 0)),
            (WpfHorizontalAlignment.Right, VerticalAlignment.Top, -1, 1, new Thickness(0, inset, inset, 0)),
            (WpfHorizontalAlignment.Left, VerticalAlignment.Bottom, 1, -1, new Thickness(inset, 0, 0, inset)),
            (WpfHorizontalAlignment.Right, VerticalAlignment.Bottom, -1, -1, new Thickness(0, 0, inset, inset))
        };

        foreach (var (h, v, sx, sy, margin) in specs)
        {
            var path = CreatePath(geometryData, strokeThickness, opacity);
            path.HorizontalAlignment = h;
            path.VerticalAlignment = v;
            path.Margin = margin;
            if (sx != 1 || sy != 1)
            {
                path.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
                path.RenderTransform = new ScaleTransform(sx, sy);
            }
            root.Children.Add(path);
        }
    }

    private static void AddTopBottomCenterOrnaments(Grid root, string geometryData, double strokeThickness, double inset, double opacity)
    {
        var top = CreatePath(geometryData, strokeThickness, opacity);
        top.HorizontalAlignment = WpfHorizontalAlignment.Center;
        top.VerticalAlignment = VerticalAlignment.Top;
        top.Margin = new Thickness(0, inset, 0, 0);
        root.Children.Add(top);

        var bottom = CreatePath(geometryData, strokeThickness, opacity);
        bottom.HorizontalAlignment = WpfHorizontalAlignment.Center;
        bottom.VerticalAlignment = VerticalAlignment.Bottom;
        bottom.Margin = new Thickness(0, 0, 0, inset);
        bottom.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        bottom.RenderTransform = new ScaleTransform(1, -1);
        root.Children.Add(bottom);
    }

    private static void AddLeftRightCenterOrnaments(Grid root, string geometryData, double strokeThickness, double inset, double opacity)
    {
        var left = CreatePath(geometryData, strokeThickness, opacity);
        left.HorizontalAlignment = WpfHorizontalAlignment.Left;
        left.VerticalAlignment = VerticalAlignment.Center;
        left.Margin = new Thickness(inset, 0, 0, 0);
        root.Children.Add(left);

        var right = CreatePath(geometryData, strokeThickness, opacity);
        right.HorizontalAlignment = WpfHorizontalAlignment.Right;
        right.VerticalAlignment = VerticalAlignment.Center;
        right.Margin = new Thickness(0, 0, inset, 0);
        right.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        right.RenderTransform = new ScaleTransform(-1, 1);
        root.Children.Add(right);
    }

    // =========================================================================
    // SHAPE-ADAPTIVE OVERLAYS FOR OCTAGON & CIRCULAR MEDALLION (ALL 15 FRAMES!)
    // =========================================================================

    public static UIElement? CreateOctagonOrnamentsOverlay(
        WidgetFrameStyle style,
        double w,
        double h,
        double chamfer,
        System.Windows.Media.Brush metallicBrush,
        System.Windows.Media.Brush subtleBrush,
        System.Windows.Media.Brush standardBorderBrush,
        System.Windows.Media.Brush innerGlowBrush)
    {
        if (style == WidgetFrameStyle.Borderless) return null;

        var root = new Grid { Width = w, Height = h, IsHitTestVisible = false };

        if (style is WidgetFrameStyle.ModernGlass or WidgetFrameStyle.SharpMinimal)
        {
            root.Children.Add(new WpfPath
            {
                Data = BuildOctagonGeometry(0.8, 0.8, Math.Max(40, w - 1.6), Math.Max(40, h - 1.6), chamfer),
                Stroke = standardBorderBrush,
                StrokeThickness = style == WidgetFrameStyle.SharpMinimal ? 1.5 : 1.15,
                StrokeLineJoin = PenLineJoin.Miter
            });
            return root;
        }

        if (style == WidgetFrameStyle.GoldGlow)
        {
            root.Children.Add(new WpfPath
            {
                Data = BuildOctagonGeometry(1.2, 1.2, Math.Max(40, w - 2.4), Math.Max(40, h - 2.4), chamfer - 0.6),
                Stroke = metallicBrush,
                StrokeThickness = 2.3,
                StrokeLineJoin = PenLineJoin.Miter
            });
            root.Children.Add(new WpfPath
            {
                Data = BuildOctagonGeometry(4.2, 4.2, Math.Max(36, w - 8.4), Math.Max(36, h - 8.4), Math.Max(8, chamfer - 2.2)),
                Stroke = innerGlowBrush,
                StrokeThickness = 1.0,
                StrokeLineJoin = PenLineJoin.Miter
            });
            return root;
        }

        // All 11 Classic Vietnamese Ornate Frames adapted cleanly onto the 8-sided Octagon!
        root.Children.Add(new WpfPath
        {
            Data = BuildOctagonGeometry(1.1, 1.1, Math.Max(40, w - 2.2), Math.Max(40, h - 2.2), chamfer - 0.6),
            Stroke = metallicBrush,
            StrokeThickness = style is WidgetFrameStyle.ClassicLongevity or WidgetFrameStyle.ClassicLacquered ? 2.2 : 1.9,
            StrokeLineJoin = PenLineJoin.Miter
        });
        root.Children.Add(new WpfPath
        {
            Data = BuildOctagonGeometry(5.6, 5.6, Math.Max(36, w - 11.2), Math.Max(36, h - 11.2), Math.Max(8, chamfer - 3.2)),
            Stroke = subtleBrush,
            StrokeThickness = 1.0,
            StrokeLineJoin = PenLineJoin.Miter
        });

        if (style is WidgetFrameStyle.ClassicLongevity or WidgetFrameStyle.ClassicLacquered)
        {
            root.Children.Add(new WpfPath
            {
                Data = BuildOctagonGeometry(8.5, 8.5, Math.Max(32, w - 17.0), Math.Max(32, h - 17.0), Math.Max(6, chamfer - 5.0)),
                Stroke = subtleBrush,
                StrokeThickness = 0.6,
                Opacity = 0.65,
                StrokeLineJoin = PenLineJoin.Miter
            });
        }

        // Add each classic frame's signature Vietnamese top & bottom center crest + 4 bevel studs
        string? topCrest = GetCenterCrestGeometry(style);
        if (!string.IsNullOrEmpty(topCrest))
        {
            AddTopBottomCenterOrnaments(root, topCrest, 1.12, 2.2, 0.90);
        }

        string? sideCrest = GetSideCrestGeometry(style);
        if (!string.IsNullOrEmpty(sideCrest))
        {
            AddLeftRightCenterOrnaments(root, sideCrest, 1.08, 2.2, 0.78);
        }

        // Crisp bevel-corner accent markers matching the 4 chamfered edges
        var bevelCanvas = new Canvas { Width = w, Height = h, IsHitTestVisible = false };
        double mid = chamfer * 0.52;
        var bevelPoints = new[]
        {
            new System.Windows.Point(mid, mid),
            new System.Windows.Point(w - mid, mid),
            new System.Windows.Point(mid, h - mid),
            new System.Windows.Point(w - mid, h - mid)
        };
        foreach (var pt in bevelPoints)
        {
            var stud = new WpfPath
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

    public static UIElement? CreateCircularOrnamentsOverlay(
        WidgetFrameStyle style,
        double diameter,
        System.Windows.Media.Brush metallicBrush,
        System.Windows.Media.Brush subtleBrush,
        System.Windows.Media.Brush standardBorderBrush,
        System.Windows.Media.Brush innerGlowBrush)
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
            AddRing(canvas, diameter - 10.0, 5.0, innerGlowBrush, 1.1);
            return root;
        }

        // All 11 Classic Vietnamese Ornate Frames rendered concentrically on the Circular Medallion!
        AddRing(canvas, diameter - 2.4, 1.2, metallicBrush, 2.3);
        AddRing(canvas, diameter - 15.0, 7.5, subtleBrush, 1.0);

        if (style is WidgetFrameStyle.ClassicLongevity or WidgetFrameStyle.ClassicLacquered or WidgetFrameStyle.ClassicDongSon)
        {
            AddRing(canvas, diameter - 21.0, 10.5, subtleBrush, 0.65);
        }

        // Style-specific Vietnamese radial dial pattern around the circular rim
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
                // Lạc Việt Đông Sơn sawtooth sun-ray ring!
                double rOuter = r - 3.5;
                double rInner = r - (cardinal ? 12.0 : 8.5);
                double spread = Math.PI / tickCount * 0.65;
                var tooth = new Polyline
                {
                    Points =
                    [
                        new System.Windows.Point(r + Math.Cos(rad - spread) * rOuter, r + Math.Sin(rad - spread) * rOuter),
                        new System.Windows.Point(r + Math.Cos(rad) * rInner, r + Math.Sin(rad) * rInner),
                        new System.Windows.Point(r + Math.Cos(rad + spread) * rOuter, r + Math.Sin(rad + spread) * rOuter)
                    ],
                    Stroke = metallicBrush,
                    StrokeThickness = cardinal ? 1.35 : 0.9,
                    Opacity = cardinal ? 0.92 : 0.68
                };
                canvas.Children.Add(tooth);
            }
            else if (style == WidgetFrameStyle.ClassicLacquered)
            {
                // Mother-of-pearl inlaid diamonds around the dial
                double rm = r - 5.2;
                double cx = r + Math.Cos(rad) * rm;
                double cy = r + Math.Sin(rad) * rm;
                double d = cardinal ? 4.0 : 2.6;
                var dia = new Polygon
                {
                    Points = [new(cx, cy - d), new(cx + d, cy), new(cx, cy + d), new(cx - d, cy)],
                    Stroke = metallicBrush,
                    Fill = cardinal ? metallicBrush : subtleBrush,
                    StrokeThickness = 0.85,
                    Opacity = cardinal ? 0.92 : 0.7
                };
                canvas.Children.Add(dia);
            }
            else if (style == WidgetFrameStyle.ClassicCoin && cardinal)
            {
                // Ancient square-hole coins at 12 / 3 / 6 / 9 o'clock
                double rm = r - 7.5;
                double cx = r + Math.Cos(rad) * rm;
                double cy = r + Math.Sin(rad) * rm;
                var coin = new Ellipse { Width = 10, Height = 10, Stroke = metallicBrush, StrokeThickness = 1.2 };
                Canvas.SetLeft(coin, cx - 5);
                Canvas.SetTop(coin, cy - 5);
                canvas.Children.Add(coin);
                var hole = new System.Windows.Shapes.Rectangle { Width = 3.6, Height = 3.6, Stroke = metallicBrush, StrokeThickness = 0.9 };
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
                    X1 = r + Math.Cos(rad) * rInner,
                    Y1 = r + Math.Sin(rad) * rInner,
                    X2 = r + Math.Cos(rad) * rOuter,
                    Y2 = r + Math.Sin(rad) * rOuter,
                    Stroke = metallicBrush,
                    StrokeThickness = cardinal ? 1.8 : 1.0,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    Opacity = cardinal ? 0.92 : 0.56
                });
            }
        }

        // Also place top & bottom classic Vietnamese crest neatly inside the ring apex
        string? crest = GetCenterCrestGeometry(style);
        if (!string.IsNullOrEmpty(crest))
        {
            AddTopBottomCenterOrnaments(root, crest, 1.05, 5.5, 0.88);
        }

        return root;
    }

    private static void AddRing(Canvas canvas, double size, double offset, System.Windows.Media.Brush stroke, double thickness)
    {
        var ring = new Ellipse { Width = size, Height = size, Stroke = stroke, StrokeThickness = thickness };
        Canvas.SetLeft(ring, offset);
        Canvas.SetTop(ring, offset);
        canvas.Children.Add(ring);
    }

    public static PathGeometry BuildOctagonGeometry(double x, double y, double w, double h, double c)
    {
        double cut = Math.Min(c, Math.Min(w, h) * 0.28);
        var fig = new PathFigure { StartPoint = new System.Windows.Point(x + cut, y), IsClosed = true };
        fig.Segments.Add(new LineSegment(new System.Windows.Point(x + w - cut, y), true));
        fig.Segments.Add(new LineSegment(new System.Windows.Point(x + w, y + cut), true));
        fig.Segments.Add(new LineSegment(new System.Windows.Point(x + w, y + h - cut), true));
        fig.Segments.Add(new LineSegment(new System.Windows.Point(x + w - cut, y + h), true));
        fig.Segments.Add(new LineSegment(new System.Windows.Point(x + cut, y + h), true));
        fig.Segments.Add(new LineSegment(new System.Windows.Point(x, y + h - cut), true));
        fig.Segments.Add(new LineSegment(new System.Windows.Point(x, y + cut), true));
        var geo = new PathGeometry([fig]);
        geo.Freeze();
        return geo;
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
