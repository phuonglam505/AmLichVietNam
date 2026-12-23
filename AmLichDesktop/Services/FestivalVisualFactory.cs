using System.Windows;
using System.Windows.Media;
using WpfBrush = System.Windows.Media.Brush;
using MediaColor = System.Windows.Media.Color;

namespace AmLichDesktop.Services;

public sealed record FestivalVisualPalette(
    WpfBrush HeroOverlayBrush,
    WpfBrush BannerBgBrush,
    WpfBrush BannerBorderBrush,
    WpfBrush TitleBrush,
    WpfBrush EmblemBrush,
    WpfBrush CornerStrokeBrush,
    Geometry BannerEmblemGeometry,
    Geometry CornerMotifGeometry,
    MediaColor NumberGlowColor,
    WpfBrush NumberHighlightBrush,
    double PulseDurationSeconds,
    double PulseMinOpacity);

/// <summary>
/// Provides culturally respectful, lightweight, frozen vector palettes &amp; motifs
/// tailored to each Vietnamese holiday mood (Tết xuân, Quốc lễ, Tri ân tưởng niệm,
/// Văn hóa &amp; nghề nghiệp, Trung Thu trăng rằm, Phụ nữ &amp; Gia đình, Giáng sinh).
/// </summary>
public static class FestivalVisualFactory
{
    private static readonly Dictionary<FestivalMood, FestivalVisualPalette> Cache = new();

    public static FestivalVisualPalette GetPalette(FestivalMood mood)
    {
        if (Cache.TryGetValue(mood, out var existing))
        {
            return existing;
        }

        var built = mood switch
        {
            // 1. Tết Nguyên Đán & Giao Thừa: Đỏ son – Hoa mai vàng – Pháo hoa xuân
            FestivalMood.TetSpring => new FestivalVisualPalette(
                HeroOverlayBrush: MakeGrad(
                    (112, 185, 28, 28, 0.0),
                    (66, 217, 119, 6, 0.5),
                    (96, 153, 27, 27, 1.0)),
                BannerBgBrush: MakeHorizGrad(
                    (218, 153, 27, 27, 0.0),
                    (232, 185, 28, 28, 0.5),
                    (218, 153, 27, 27, 1.0)),
                BannerBorderBrush: MakeSolid(220, 253, 224, 71),
                TitleBrush: MakeSolid(255, 254, 240, 138),
                EmblemBrush: MakeSolid(255, 253, 224, 71),
                CornerStrokeBrush: MakeSolid(225, 253, 224, 71),
                // 5-petal Apricot Blossom (Hoa Mai)
                BannerEmblemGeometry: ParseGeo("M 5,3.2 C 3.8,0.5 6.2,0.5 5,3.2 M 6.6,4.4 C 9.5,3.4 9.0,6.2 6.6,4.4 M 6.0,6.6 C 8.0,9.2 5.4,10.0 6.0,6.6 M 4.0,6.6 C 2.0,9.2 4.6,10.0 4.0,6.6 M 3.4,4.4 C 0.5,3.4 1.0,6.2 3.4,4.4 M 5,4.2 A 0.9,0.9 0 1 1 4.99,4.2 Z"),
                CornerMotifGeometry: ParseGeo("M 10,8 C 8.5,4.8 11.5,4.8 10,8 M 11.8,9.4 C 15,8.2 14.2,11.2 11.8,9.4 M 11,11.6 C 13.4,14.2 10.4,15.2 11,11.6 M 9,11.6 C 6.6,14.2 9.6,15.2 9,11.6 M 8.2,9.4 C 5,8.2 5.8,11.2 8.2,9.4 M 10,9.2 A 1,1 0 1 1 9.99,9.2 Z M 20,4 L 20,8 M 18,6 L 22,6 M 4,20 L 4,24 M 2,22 L 6,22"),
                NumberGlowColor: MediaColor.FromRgb(217, 119, 6),
                NumberHighlightBrush: MakeSolid(255, 254, 240, 138),
                PulseDurationSeconds: 2.2,
                PulseMinOpacity: 0.72),

            // 2. Quốc lễ & Ngày lịch sử hào hùng (30/4, 2/9, 1/5, 19/8, 22/12...): Đỏ cờ – Sao vàng tỏa sáng
            FestivalMood.NationalPride => new FestivalVisualPalette(
                HeroOverlayBrush: MakeGrad(
                    (104, 185, 28, 28, 0.0),
                    (58, 153, 27, 27, 0.52),
                    (86, 127, 29, 29, 1.0)),
                BannerBgBrush: MakeHorizGrad(
                    (222, 153, 27, 27, 0.0),
                    (236, 200, 30, 30, 0.5),
                    (222, 153, 27, 27, 1.0)),
                BannerBorderBrush: MakeSolid(230, 250, 204, 21),
                TitleBrush: MakeSolid(255, 254, 240, 138),
                EmblemBrush: MakeSolid(255, 250, 204, 21),
                CornerStrokeBrush: MakeSolid(220, 250, 204, 21),
                // Classic 5-pointed National Gold Star
                BannerEmblemGeometry: ParseGeo("M 5,0 L 6.4,3.4 L 10,3.8 L 7.2,6.2 L 8.1,9.8 L 5,7.9 L 1.9,9.8 L 2.8,6.2 L 0,3.8 L 3.6,3.4 Z"),
                // Radiating Star & Laurel Rays
                CornerMotifGeometry: ParseGeo("M 10,2 L 11.6,6.4 L 16.2,6.8 L 12.6,9.8 L 13.8,14.2 L 10,11.6 L 6.2,14.2 L 7.4,9.8 L 3.8,6.8 L 8.4,6.4 Z M 19,4 L 22,2 M 20,9 L 23,9 M 4,19 L 2,22"),
                NumberGlowColor: MediaColor.FromRgb(234, 179, 8),
                NumberHighlightBrush: MakeSolid(255, 254, 240, 138),
                PulseDurationSeconds: 2.8,
                PulseMinOpacity: 0.78),

            // 3. Tri ân & Tưởng niệm trang nghiêm (27/7, Giỗ Tổ 10/3, Vu Lan, Phật Đản, 19/5): Nâu đồng trầm – Hoa Sen & Ánh nến thành kính
            FestivalMood.SolemnGratitude => new FestivalVisualPalette(
                HeroOverlayBrush: MakeGrad(
                    (78, 69, 26, 3, 0.0),
                    (52, 120, 53, 15, 0.52),
                    (72, 41, 37, 36, 1.0)),
                BannerBgBrush: MakeHorizGrad(
                    (214, 92, 45, 12, 0.0),
                    (226, 120, 53, 15, 0.5),
                    (214, 92, 45, 12, 1.0)),
                BannerBorderBrush: MakeSolid(190, 245, 194, 107),
                TitleBrush: MakeSolid(255, 253, 230, 138),
                EmblemBrush: MakeSolid(255, 251, 191, 36),
                CornerStrokeBrush: MakeSolid(195, 251, 191, 36),
                // Pure Lotus Blossom (Hoa Sen tri ân)
                BannerEmblemGeometry: ParseGeo("M 5,0.5 C 3.3,3.2 3.3,6.6 5,8.8 C 6.7,6.6 6.7,3.2 5,0.5 Z M 5,8.5 C 2.2,8.0 0.5,6.0 0,3.4 C 2.4,4.0 3.9,5.8 5,8.5 M 5,8.5 C 7.8,8.0 9.5,6.0 10,3.4 C 7.6,4.0 6.1,5.8 5,8.5"),
                // Solemn Lotus + Gentle Memorial Flame
                CornerMotifGeometry: ParseGeo("M 11,3 C 8.6,6.8 8.6,11.2 11,14.5 C 13.4,11.2 13.4,6.8 11,3 Z M 11,14 C 7.2,13.4 4.8,10.6 3.5,7 C 7.0,7.8 9.2,10.2 11,14 M 11,14 C 14.8,13.4 17.2,10.6 18.5,7 C 15.0,7.8 12.8,10.2 11,14 M 5,17 Q 11,15.5 17,17"),
                NumberGlowColor: MediaColor.FromRgb(180, 83, 9),
                NumberHighlightBrush: MakeSolid(255, 253, 230, 138),
                PulseDurationSeconds: 4.2,
                PulseMinOpacity: 0.86),

            // 4. Văn hóa, Giáo dục, Nghề nghiệp (24/11, 20/11, 27/2, 21/4, 23/11...): Ngọc trầm – Hoa Sen & Mặt trời Đông Sơn
            FestivalMood.CulturalHeritage => new FestivalVisualPalette(
                HeroOverlayBrush: MakeGrad(
                    (74, 15, 76, 68, 0.0),
                    (46, 180, 83, 9, 0.52),
                    (72, 13, 62, 56, 1.0)),
                BannerBgBrush: MakeHorizGrad(
                    (214, 17, 94, 89, 0.0),
                    (226, 15, 118, 110, 0.5),
                    (214, 17, 94, 89, 1.0)),
                BannerBorderBrush: MakeSolid(215, 251, 191, 36),
                TitleBrush: MakeSolid(255, 254, 240, 138),
                EmblemBrush: MakeSolid(255, 253, 224, 71),
                CornerStrokeBrush: MakeSolid(205, 253, 224, 71),
                // Open Book / Lotus Heritage Emblem
                BannerEmblemGeometry: ParseGeo("M 5,0.8 C 3.4,3.4 3.4,6.4 5,8.6 C 6.6,6.4 6.6,3.4 5,0.8 Z M 5,8.2 C 2.4,7.8 0.8,5.8 0.2,3.4 C 2.5,4.2 3.9,5.8 5,8.2 M 5,8.2 C 7.6,7.8 9.2,5.8 9.8,3.4 C 7.5,4.2 6.1,5.8 5,8.2"),
                // Dong Son Sun Circle + Filigree Arc
                CornerMotifGeometry: ParseGeo("M 10,4 A 6,6 0 1 1 9.99,4 Z M 10,7 A 3,3 0 1 1 9.99,7 Z M 10,1 L 10,3 M 10,17 L 10,19 M 1,10 L 3,10 M 17,10 L 19,10 M 3.5,3.5 L 5,5 M 15,15 L 16.5,16.5"),
                NumberGlowColor: MediaColor.FromRgb(217, 119, 6),
                NumberHighlightBrush: MakeSolid(255, 254, 240, 138),
                PulseDurationSeconds: 3.4,
                PulseMinOpacity: 0.82),

            // 5. Tết Trung Thu & Nguyên Tiêu: Đêm xanh trăng rằm – Trăng lưỡi liềm & Đèn lồng
            FestivalMood.MoonlightLantern => new FestivalVisualPalette(
                HeroOverlayBrush: MakeGrad(
                    (96, 30, 58, 138, 0.0),
                    (58, 49, 46, 129, 0.55),
                    (88, 15, 23, 42, 1.0)),
                BannerBgBrush: MakeHorizGrad(
                    (218, 30, 58, 138, 0.0),
                    (230, 55, 48, 163, 0.5),
                    (218, 30, 58, 138, 1.0)),
                BannerBorderBrush: MakeSolid(225, 253, 224, 71),
                TitleBrush: MakeSolid(255, 254, 240, 138),
                EmblemBrush: MakeSolid(255, 253, 224, 71),
                CornerStrokeBrush: MakeSolid(225, 253, 224, 71),
                // Crescent Moon & Star
                BannerEmblemGeometry: ParseGeo("M 6.8,1 A 4.4,4.4 0 1 0 9.4,7.6 A 3.4,3.4 0 1 1 6.8,1 Z"),
                // Full Moon / Crescent + Lantern + Stars
                CornerMotifGeometry: ParseGeo("M 11,2 A 6.5,6.5 0 1 0 15.5,12.5 A 5,5 0 1 1 11,2 Z M 18,4 L 18,8 M 16,6 L 20,6 M 4,18 L 4,21 M 2.5,19.5 L 5.5,19.5"),
                NumberGlowColor: MediaColor.FromRgb(250, 204, 21),
                NumberHighlightBrush: MakeSolid(255, 254, 240, 138),
                PulseDurationSeconds: 2.6,
                PulseMinOpacity: 0.72),

            // 6. Phụ nữ, Gia đình, Thiếu nhi (8/3, 20/10, 28/6, 1/6): Hồng đào ấm áp – Hoa & Trái tim yêu thương
            FestivalMood.WarmCelebration => new FestivalVisualPalette(
                HeroOverlayBrush: MakeGrad(
                    (84, 157, 23, 77, 0.0),
                    (48, 190, 24, 93, 0.5),
                    (78, 136, 19, 55, 1.0)),
                BannerBgBrush: MakeHorizGrad(
                    (214, 157, 23, 77, 0.0),
                    (228, 190, 24, 93, 0.5),
                    (214, 157, 23, 77, 1.0)),
                BannerBorderBrush: MakeSolid(220, 251, 207, 232),
                TitleBrush: MakeSolid(255, 255, 241, 242),
                EmblemBrush: MakeSolid(255, 253, 164, 175),
                CornerStrokeBrush: MakeSolid(220, 251, 207, 232),
                // Warm Heart Emblem
                BannerEmblemGeometry: ParseGeo("M 5,8.8 C 1.2,6.2 0.2,3.8 1.4,2.0 C 2.4,0.6 4.2,0.9 5,2.4 C 5.8,0.9 7.6,0.6 8.6,2.0 C 9.8,3.8 8.8,6.2 5,8.8 Z"),
                // Gentle Heart & Blooming Petal Sparkles
                CornerMotifGeometry: ParseGeo("M 10,14 C 5.2,10.8 4,7.8 5.5,5.6 C 6.8,3.8 9,4.2 10,6.2 C 11,4.2 13.2,3.8 14.5,5.6 C 16,7.8 14.8,10.8 10,14 Z M 19,5 L 19,9 M 17,7 L 21,7 M 4,18 L 4,21 M 2.5,19.5 L 5.5,19.5"),
                NumberGlowColor: MediaColor.FromRgb(244, 114, 182),
                NumberHighlightBrush: MakeSolid(255, 255, 241, 242),
                PulseDurationSeconds: 2.5,
                PulseMinOpacity: 0.76),

            // 7. Lễ Giáng sinh (24–25/12): Xanh lá thông – Đỏ ấm – Bông tuyết 6 cánh
            FestivalMood.WinterChristmas => new FestivalVisualPalette(
                HeroOverlayBrush: MakeGrad(
                    (92, 20, 83, 45, 0.0),
                    (54, 22, 101, 52, 0.5),
                    (86, 127, 29, 29, 1.0)),
                BannerBgBrush: MakeHorizGrad(
                    (218, 20, 83, 45, 0.0),
                    (228, 153, 27, 27, 0.5),
                    (218, 20, 83, 45, 1.0)),
                BannerBorderBrush: MakeSolid(220, 253, 224, 71),
                TitleBrush: MakeSolid(255, 254, 249, 195),
                EmblemBrush: MakeSolid(255, 224, 242, 254),
                CornerStrokeBrush: MakeSolid(220, 224, 242, 254),
                // 6-ray Snowflake
                BannerEmblemGeometry: ParseGeo("M 5,0 L 5,10 M 0.7,2.5 L 9.3,7.5 M 9.3,2.5 L 0.7,7.5"),
                // Detailed Snowflake & Winter Star
                CornerMotifGeometry: ParseGeo("M 10,2 L 10,18 M 3,6 L 17,14 M 17,6 L 3,14 M 8,4 L 10,6 L 12,4 M 8,16 L 10,14 L 12,16 M 19,5 L 19,9 M 17,7 L 21,7"),
                NumberGlowColor: MediaColor.FromRgb(253, 224, 71),
                NumberHighlightBrush: MakeSolid(255, 254, 249, 195),
                PulseDurationSeconds: 2.8,
                PulseMinOpacity: 0.74),

            _ => GetPalette(FestivalMood.TetSpring)
        };

        Cache[mood] = built;
        return built;
    }

    private static Geometry ParseGeo(string data)
    {
        var g = Geometry.Parse(data);
        g.Freeze();
        return g;
    }

    private static SolidColorBrush MakeSolid(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(MediaColor.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }

    private static LinearGradientBrush MakeGrad(params (byte A, byte R, byte G, byte B, double Offset)[] stops)
    {
        var col = new GradientStopCollection();
        foreach (var (a, r, g, b, off) in stops)
            col.Add(new GradientStop(MediaColor.FromArgb(a, r, g, b), off));
        var brush = new LinearGradientBrush(col, new System.Windows.Point(0, 0), new System.Windows.Point(1, 1));
        brush.Freeze();
        return brush;
    }

    private static LinearGradientBrush MakeHorizGrad(params (byte A, byte R, byte G, byte B, double Offset)[] stops)
    {
        var col = new GradientStopCollection();
        foreach (var (a, r, g, b, off) in stops)
            col.Add(new GradientStop(MediaColor.FromArgb(a, r, g, b), off));
        var brush = new LinearGradientBrush(col, new System.Windows.Point(0, 0), new System.Windows.Point(1, 0));
        brush.Freeze();
        return brush;
    }
}
