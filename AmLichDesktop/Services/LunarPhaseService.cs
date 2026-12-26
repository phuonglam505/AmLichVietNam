using AmLichDesktop.Models;

namespace AmLichDesktop.Services;

public sealed record MoonPhaseInfo(
    double PhaseProgress,        // 0.0 = New Moon (Mùng 1), 0.25 = First Quarter, 0.5 = Full Moon (Rằm), 0.75 = Last Quarter
    double IlluminationPercent,  // 0..100
    int LunarDay,                // 1..30
    string PhaseNameVi,          // e.g. "Trăng tròn (Rằm)"
    string PhaseShortVi,         // e.g. "Trăng tròn"
    string PoeticNote,           // Vietnamese description
    int DaysToFullMoon,          // 0 if today is Rằm (15 ÂL)
    int DaysToNewMoon            // 0 if today is Mùng 1 (1 ÂL)
);

/// <summary>
/// Astronomical Lunar Phase calculator aligned with the Vietnamese Lunar Calendar (UTC+7).
/// Uses Jean Meeus's New Moon ephemeris from LunarCalendarEngine for smooth, accurate phase angles
/// and SVG-compatible normalized terminator path generation for both WPF and Avalonia.
/// </summary>
public static class LunarPhaseService
{
    private const double SynodicMonth = 29.530588853;

    public static MoonPhaseInfo GetPhaseInfo(DateTime solarDate, LunarDate? precomputedLunar = null)
    {
        var date = solarDate.Date;
        var lunar = precomputedLunar ?? LunarCalendarEngine.GetLunarDate(date);

        // Compute exact astronomical phase progress using enclosing Meeus New Moons at local evening (20:00 UTC+7 = 13:00 UTC)
        int jdn = LunarCalendarEngine.JdFromDate(date.Day, date.Month, date.Year);
        double jdEveningUtc = jdn + (13.0 - 12.0) / 24.0; // Julian day starts at 12:00 UTC
        int kApprox = (int)Math.Floor((jdEveningUtc - 2415020.75933) / SynodicMonth);

        double nmPrev = LunarCalendarEngine.NewMoon(kApprox);
        double nmNext = LunarCalendarEngine.NewMoon(kApprox + 1);
        while (nmNext <= jdEveningUtc)
        {
            kApprox++;
            nmPrev = nmNext;
            nmNext = LunarCalendarEngine.NewMoon(kApprox + 1);
        }
        while (nmPrev > jdEveningUtc)
        {
            kApprox--;
            nmNext = nmPrev;
            nmPrev = LunarCalendarEngine.NewMoon(kApprox);
        }

        double cycleLength = Math.Max(28.5, nmNext - nmPrev);
        double phase = Math.Clamp((jdEveningUtc - nmPrev) / cycleLength, 0.0, 0.9999);

        // Keep visual phase tightly faithful to traditional Vietnamese Lunar Day on key days (Mùng 1 & Rằm 15)
        if (lunar.Day == 1 && phase > 0.92) phase = 0.01;
        if (lunar.Day == 15)
        {
            // Ensure Rằm displays near-full (97%..100%)
            phase = Math.Clamp(phase, 0.47, 0.53);
        }

        double illumination = Math.Clamp((1.0 - Math.Cos(2.0 * Math.PI * phase)) * 50.0, 0.0, 100.0);
        if (lunar.Day == 1 && illumination < 3.0) illumination = Math.Round(illumination, 1);
        else illumination = Math.Round(illumination);

        // Find exact days until next Rằm (15 ÂL) and next Mùng 1 (1 ÂL)
        int daysToFull = 0;
        int daysToNew = 0;
        if (lunar.Day != 15)
        {
            for (int i = 1; i <= 32; i++)
            {
                if (LunarCalendarEngine.GetLunarDate(date.AddDays(i)).Day == 15)
                {
                    daysToFull = i;
                    break;
                }
            }
        }
        if (lunar.Day != 1)
        {
            for (int i = 1; i <= 32; i++)
            {
                if (LunarCalendarEngine.GetLunarDate(date.AddDays(i)).Day == 1)
                {
                    daysToNew = i;
                    break;
                }
            }
        }

        var (nameVi, shortVi, note) = ClassifyPhase(lunar.Day, phase);

        return new MoonPhaseInfo(
            PhaseProgress: phase,
            IlluminationPercent: illumination,
            LunarDay: lunar.Day,
            PhaseNameVi: nameVi,
            PhaseShortVi: shortVi,
            PoeticNote: note,
            DaysToFullMoon: daysToFull,
            DaysToNewMoon: daysToNew);
    }

    private static (string NameVi, string ShortVi, string Note) ClassifyPhase(int lunarDay, double phase)
    {
        if (lunarDay == 1 || phase < 0.035 || phase >= 0.965)
            return ("Trăng non (Sóc)", "Trăng non", "Khởi đầu tháng Âm mới — Mùng 1 cát lành");
        if (lunarDay == 15 || (phase >= 0.465 && phase <= 0.535))
            return ("Trăng tròn (Rằm)", "Trăng tròn", "Đêm Rằm trăng tỏ — Viên mãn, sum vầy");
        if (phase < 0.215)
            return ("Trăng lưỡi liềm đầu tháng", "Lưỡi liềm", "Vầng trăng mảnh dần sáng nơi trời Tây");
        if (phase < 0.285)
            return ("Trăng bán nguyệt (Thượng huyền)", "Thượng huyền", "Nửa vầng trăng sáng — Giữa tuần đầu tháng");
        if (phase < 0.465)
            return ("Trăng khuyết đầu tháng", "Trăng khuyết", "Trăng đang tròn dần hướng về đêm Rằm");
        if (phase < 0.715)
            return ("Trăng khuyết cuối tháng", "Trăng khuyết", "Ánh trăng dịu êm sau đêm Rằm tỏa sáng");
        if (phase < 0.785)
            return ("Trăng bán nguyệt (Hạ huyền)", "Hạ huyền", "Nửa vầng trăng muộn — Dịu dàng cuối tháng");
        return ("Trăng tàn cuối tháng", "Trăng tàn", "Lưỡi liềm mảnh khép lại một tuần trăng");
    }

    /// <summary>
    /// Generates an SVG path data string for the illuminated portion of a Moon disc centered at (cx, cy) with radius r.
    /// Compatible with both WPF Geometry.Parse and Avalonia StreamGeometry.Parse!
    /// Returns empty string when illumination is effectively 0% (New Moon).
    /// </summary>
    public static string BuildLitMoonPathData(double cx, double cy, double r, double phaseProgress)
    {
        double p = ((phaseProgress % 1.0) + 1.0) % 1.0;

        // Almost totally dark (New Moon)
        if (p < 0.015 || p > 0.985)
        {
            return string.Empty;
        }

        // Almost totally bright (Full Moon) — two semicircles forming a complete circle
        if (p > 0.485 && p < 0.515)
        {
            double topY = cy - r;
            double botY = cy + r;
            return string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"M {cx:F2},{topY:F2} A {r:F2},{r:F2} 0 1 1 {cx:F2},{botY:F2} A {r:F2},{r:F2} 0 1 1 {cx:F2},{topY:F2} Z");
        }

        // Northern-hemisphere (Vietnam) view:
        // Waxing (0 < p < 0.5): right limb is lit.
        // Waning (0.5 < p < 1): left limb is lit.
        bool waxing = p < 0.5;
        double top = cy - r;
        double bottom = cy + r;

        // Terminator ellipse horizontal radius rx = r * |cos(2*pi*p)|
        double cosPhase = Math.Cos(2.0 * Math.PI * p);
        double rx = Math.Max(0.4, r * Math.Abs(cosPhase));

        // Outer semicircle from top -> bottom along the lit limb:
        // Right limb = sweep 1 (clockwise), Left limb = sweep 0 (counter-clockwise)
        int outerSweep = waxing ? 1 : 0;

        // Inner terminator arc from bottom -> top:
        // When gibbous (cosPhase < 0, i.e., 0.25 < p < 0.75), lit area bulges PAST the center line:
        //   - waxing gibbous: inner arc bows to the LEFT (sweep 1 from bottom to top)
        //   - waning gibbous: inner arc bows to the RIGHT (sweep 0 from bottom to top)
        // When crescent (cosPhase > 0, i.e., p < 0.25 or p > 0.75), lit area stays on ONE side:
        //   - waxing crescent: inner arc bows to the RIGHT (sweep 0 from bottom to top)
        //   - waning crescent: inner arc bows to the LEFT (sweep 1 from bottom to top)
        bool isGibbous = cosPhase < 0;
        int innerSweep = waxing
            ? (isGibbous ? 1 : 0)
            : (isGibbous ? 0 : 1);

        return string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"M {cx:F2},{top:F2} A {r:F2},{r:F2} 0 0 {outerSweep} {cx:F2},{bottom:F2} A {rx:F2},{r:F2} 0 0 {innerSweep} {cx:F2},{top:F2} Z");
    }
}
