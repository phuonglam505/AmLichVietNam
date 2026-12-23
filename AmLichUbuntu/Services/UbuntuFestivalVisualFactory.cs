using Avalonia;
using Avalonia.Media;
using AmLichDesktop.Services;

namespace AmLichUbuntu.Services;

public sealed record UbuntuFestivalPalette(
    IBrush HeroOverlayBrush,
    IBrush BannerBgBrush,
    IBrush BannerBorderBrush,
    IBrush TitleBrush,
    IBrush EmblemBrush,
    Geometry EmblemGeo,
    bool StrokeOnlyEmblem);

public static class UbuntuFestivalVisualFactory
{
    public static UbuntuFestivalPalette GetPalette(FestivalMood mood) => mood switch
    {
        FestivalMood.TetSpring => new(
            Grad("#6EB91C1C", "#42D97706", "#60991B1B"),
            Horiz("#DA991B1B", "#E8B91C1C", "#DA991B1B"),
            Solid("#DCFDE047"), Solid("#FFFEF08A"), Solid("#FFFDE047"),
            Geometry.Parse("M 5,3.2 C 3.8,0.5 6.2,0.5 5,3.2 M 6.6,4.4 C 9.5,3.4 9.0,6.2 6.6,4.4 M 6.0,6.6 C 8.0,9.2 5.4,10.0 6.0,6.6 M 4.0,6.6 C 2.0,9.2 4.6,10.0 4.0,6.6 M 3.4,4.4 C 0.5,3.4 1.0,6.2 3.4,4.4"),
            true),
        FestivalMood.NationalPride => new(
            Grad("#68B91C1C", "#3A991B1B", "#567F1D1D"),
            Horiz("#DE991B1B", "#ECC81E1E", "#DE991B1B"),
            Solid("#E6FACC15"), Solid("#FFFEF08A"), Solid("#FFFACC15"),
            Geometry.Parse("M 5,0 L 6.4,3.4 L 10,3.8 L 7.2,6.2 L 8.1,9.8 L 5,7.9 L 1.9,9.8 L 2.8,6.2 L 0,3.8 L 3.6,3.4 Z"),
            false),
        FestivalMood.SolemnGratitude => new(
            Grad("#4E451A03", "#3478350F", "#48292524"),
            Horiz("#D65C2D0C", "#E278350F", "#D65C2D0C"),
            Solid("#BEF5C26B"), Solid("#FFFDE68A"), Solid("#FFFBBF24"),
            Geometry.Parse("M 5,0.5 C 3.3,3.2 3.3,6.6 5,8.8 C 6.7,6.6 6.7,3.2 5,0.5 Z M 5,8.5 C 2.2,8.0 0.5,6.0 0,3.4 C 2.4,4.0 3.9,5.8 5,8.5 M 5,8.5 C 7.8,8.0 9.5,6.0 10,3.4 C 7.6,4.0 6.1,5.8 5,8.5"),
            false),
        FestivalMood.CulturalHeritage => new(
            Grad("#4A0F4C44", "#2EB45309", "#480D3E38"),
            Horiz("#D6115E59", "#E20F766E", "#D6115E59"),
            Solid("#D7FBBF24"), Solid("#FFFEF08A"), Solid("#FFFDE047"),
            Geometry.Parse("M 5,0.8 C 3.4,3.4 3.4,6.4 5,8.6 C 6.6,6.4 6.6,3.4 5,0.8 Z M 5,8.2 C 2.4,7.8 0.8,5.8 0.2,3.4 C 2.5,4.2 3.9,5.8 5,8.2 M 5,8.2 C 7.6,7.8 9.2,5.8 9.8,3.4 C 7.5,4.2 6.1,5.8 5,8.2"),
            false),
        FestivalMood.MoonlightLantern => new(
            Grad("#601E3A8A", "#3A312E81", "#580F172A"),
            Horiz("#DA1E3A8A", "#E63730A3", "#DA1E3A8A"),
            Solid("#E1FDE047"), Solid("#FFFEF08A"), Solid("#FFFDE047"),
            Geometry.Parse("M 6.8,1 A 4.4,4.4 0 1 0 9.4,7.6 A 3.4,3.4 0 1 1 6.8,1 Z"),
            false),
        FestivalMood.WarmCelebration => new(
            Grad("#549D174D", "#30BE185D", "#4E881337"),
            Horiz("#D69D174D", "#E4BE185D", "#D69D174D"),
            Solid("#DCFBCFE8"), Solid("#FFFFF1F2"), Solid("#FFFDA4AF"),
            Geometry.Parse("M 5,8.8 C 1.2,6.2 0.2,3.8 1.4,2.0 C 2.4,0.6 4.2,0.9 5,2.4 C 5.8,0.9 7.6,0.6 8.6,2.0 C 9.8,3.8 8.8,6.2 5,8.8 Z"),
            false),
        _ => new( // WinterChristmas
            Grad("#5C14532D", "#36166534", "#567F1D1D"),
            Horiz("#DA14532D", "#E4991B1B", "#DA14532D"),
            Solid("#DCFDE047"), Solid("#FFFEF9C3"), Solid("#FFE0F2FE"),
            Geometry.Parse("M 5,0 L 5,10 M 0.7,2.5 L 9.3,7.5 M 9.3,2.5 L 0.7,7.5"),
            true)
    };

    private static IBrush Solid(string hex) => new SolidColorBrush(Color.Parse(hex));
    private static IBrush Grad(string a, string b, string c) => new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
        GradientStops = { new(Color.Parse(a), 0), new(Color.Parse(b), 0.5), new(Color.Parse(c), 1) }
    };
    private static IBrush Horiz(string a, string b, string c) => new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
        GradientStops = { new(Color.Parse(a), 0), new(Color.Parse(b), 0.5), new(Color.Parse(c), 1) }
    };
}
