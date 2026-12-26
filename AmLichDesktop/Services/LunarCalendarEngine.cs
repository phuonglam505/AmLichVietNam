using AmLichDesktop.Models;

namespace AmLichDesktop.Services;

/// <summary>
/// Vietnamese Astronomical Lunar Calendar Engine (GMT+7),
/// based on Ho Ngoc Duc's standard Vietnamese Lunar Calendar algorithm
/// using Jean Meeus's astronomical formulas for New Moon and Solar Longitude.
/// </summary>
public static class LunarCalendarEngine
{
    public const double VietnamTimeZone = 7.0;

    private static readonly string[] Can =
    [
        "Giáp", "Ất", "Bính", "Đinh", "Mậu", "Kỷ", "Canh", "Tân", "Nhâm", "Quý"
    ];

    private static readonly string[] Chi =
    [
        "Tý", "Sửu", "Dần", "Mão", "Thìn", "Tỵ", "Ngọ", "Mùi", "Thân", "Dậu", "Tuất", "Hợi"
    ];

    private static readonly string[] ZodiacAnimals =
    [
        "Chuột", "Trâu", "Hổ", "Mèo", "Rồng", "Rắn", "Ngựa", "Dê", "Khỉ", "Gà", "Chó", "Lợn"
    ];

    private static readonly string[] ChiHourRanges =
    [
        "Tý (23h-1h)", "Sửu (1h-3h)", "Dần (3h-5h)", "Mão (5h-7h)",
        "Thìn (7h-9h)", "Tỵ (9h-11h)", "Ngọ (11h-13h)", "Mùi (13h-15h)",
        "Thân (15h-17h)", "Dậu (17h-19h)", "Tuất (19h-21h)", "Hợi (21h-23h)"
    ];

    // 30 pairs of 60 Hoa Giáp Nạp Âm (Mệnh ngày)
    private static readonly string[] NapAmElements =
    [
        "Hải trung kim", "Lư trung hỏa", "Đại lâm mộc", "Lộ bàng thổ", "Kiếm phong kim",
        "Sơn đầu hỏa", "Giản hạ thủy", "Thành đầu thổ", "Bạch lạp kim", "Dương liễu mộc",
        "Tuyền trung thủy", "Ốc thượng thổ", "Tích lịch hỏa", "Tùng bách mộc", "Trường lưu thủy",
        "Sa trung kim", "Sơn hạ hỏa", "Bình địa mộc", "Bích thượng thổ", "Kim bạch kim",
        "Phú đăng hỏa", "Thiên hà thủy", "Đại trạch thổ", "Thoa xuyến kim", "Tang đố mộc",
        "Đại khê thủy", "Sa trung thổ", "Thiên thượng hỏa", "Thạch lựu mộc", "Đại hải thủy"
    ];

    // 24 Tiết khí indexed by floor(sunLongitudeDegrees / 15) where 0° = Xuân Phân
    private static readonly string[] SolarTerms =
    [
        "Xuân Phân", "Thanh Minh", "Cốc Vũ", "Lập Hạ", "Tiểu Mãn", "Mang Chủng",
        "Hạ Chí", "Tiểu Thử", "Đại Thử", "Lập Thu", "Xử Thử", "Bạch Lộ",
        "Thu Phân", "Hàn Lộ", "Sương Giáng", "Lập Đông", "Tiểu Tuyết", "Đại Tuyết",
        "Đông Chí", "Tiểu Hàn", "Đại Hàn", "Lập Xuân", "Vũ Thủy", "Kinh Trập"
    ];

    // Giờ Hoàng Đạo indices by Day Chi (mod 6, since opposite Chi share auspicious hours)
    private static readonly int[][] AuspiciousHoursByDayChi =
    [
        [0, 1, 3, 6, 8, 9],     // Tý, Ngọ
        [2, 3, 5, 8, 10, 11],   // Sửu, Mùi
        [0, 1, 4, 5, 7, 10],    // Dần, Thân
        [0, 2, 3, 6, 7, 9],     // Mão, Dậu
        [2, 4, 5, 8, 9, 11],    // Thìn, Tuất
        [1, 4, 6, 7, 10, 11]    // Tỵ, Hợi
    ];

    // Ngày Hoàng Đạo Chi indices by (lunarMonth - 1) % 6
    private static readonly int[][] HoangDaoDayChiByMonth =
    [
        [0, 1, 5, 7],   // Tháng 1, 7
        [2, 3, 7, 9],   // Tháng 2, 8
        [4, 5, 9, 11],  // Tháng 3, 9
        [6, 7, 11, 1],  // Tháng 4, 10
        [8, 9, 1, 3],   // Tháng 5, 11
        [10, 11, 3, 5]  // Tháng 6, 12
    ];

    // Ngày Hắc Đạo Chi indices by (lunarMonth - 1) % 6
    private static readonly int[][] HacDaoDayChiByMonth =
    [
        [6, 3, 11, 9],  // Tháng 1, 7
        [8, 5, 1, 11],  // Tháng 2, 8
        [10, 7, 3, 1],  // Tháng 3, 9
        [0, 9, 5, 3],   // Tháng 4, 10
        [2, 11, 7, 5],  // Tháng 5, 11
        [4, 1, 9, 7]    // Tháng 6, 12
    ];

    public static int JdFromDate(int dd, int mm, int yy)
    {
        int a = (14 - mm) / 12;
        int y = yy + 4800 - a;
        int m = mm + 12 * a - 3;
        int jd = dd + (153 * m + 2) / 5 + 365 * y + y / 4 - y / 100 + y / 400 - 32045;
        if (jd < 2299161)
        {
            jd = dd + (153 * m + 2) / 5 + 365 * y + y / 4 - 32083;
        }
        return jd;
    }

    public static (int Day, int Month, int Year) JdToDate(int jd)
    {
        int a, b, c;
        if (jd > 2299160)
        {
            a = jd + 32044;
            b = (4 * a + 3) / 146097;
            c = a - (b * 146097) / 4;
        }
        else
        {
            b = 0;
            c = jd + 32082;
        }
        int d = (4 * c + 3) / 1461;
        int e = c - (1461 * d) / 4;
        int m = (5 * e + 2) / 153;
        int day = e - (153 * m + 2) / 5 + 1;
        int month = m + 3 - 12 * (m / 10);
        int year = b * 100 + d - 4800 + m / 10;
        return (day, month, year);
    }

    internal static double NewMoon(int k)
    {
        double t = k / 1236.85;
        double t2 = t * t;
        double t3 = t2 * t;
        double dr = Math.PI / 180.0;

        double jd1 = 2415020.75933 + 29.53058868 * k + 0.0001178 * t2 - 0.000000155 * t3;
        jd1 += 0.00033 * Math.Sin((166.56 + 132.87 * t - 0.009173 * t2) * dr);

        double m = 359.2242 + 29.10535608 * k - 0.0000333 * t2 - 0.00000347 * t3;
        double mpr = 306.0253 + 385.81691806 * k + 0.0107306 * t2 + 0.00001236 * t3;
        double f = 21.2964 + 390.67050646 * k - 0.0016528 * t2 - 0.00000239 * t3;

        double c1 = (0.1734 - 0.000393 * t) * Math.Sin(m * dr) + 0.0021 * Math.Sin(2 * dr * m);
        c1 = c1 - 0.4068 * Math.Sin(mpr * dr) + 0.0161 * Math.Sin(dr * 2 * mpr);
        c1 -= 0.0004 * Math.Sin(dr * 3 * mpr);
        c1 = c1 + 0.0104 * Math.Sin(dr * 2 * f) - 0.0051 * Math.Sin(dr * (m + mpr));
        c1 = c1 - 0.0074 * Math.Sin(dr * (m - mpr)) + 0.0004 * Math.Sin(dr * (2 * f + m));
        c1 = c1 - 0.0004 * Math.Sin(dr * (2 * f - m)) - 0.0006 * Math.Sin(dr * (2 * f + mpr));
        c1 = c1 + 0.0010 * Math.Sin(dr * (2 * f - mpr)) + 0.0005 * Math.Sin(dr * (2 * mpr + m));

        double deltat = t < -11
            ? 0.001 + 0.000839 * t + 0.0002261 * t2 - 0.00000845 * t3 - 0.000000081 * t * t3
            : -0.000278 + 0.000265 * t + 0.000262 * t2;

        return jd1 + c1 - deltat;
    }

    private static int GetNewMoonDay(int k, double timeZone)
    {
        return (int)Math.Floor(NewMoon(k) + 0.5 + timeZone / 24.0);
    }

    private static double SunLongitude(double jdn)
    {
        double t = (jdn - 2451545.0) / 36525.0;
        double t2 = t * t;
        double dr = Math.PI / 180.0;
        double m = 357.52910 + 35999.05030 * t - 0.0001559 * t2 - 0.00000048 * t * t2;
        double l0 = 280.46645 + 36000.76983 * t + 0.0003032 * t2;
        double dl = (1.914600 - 0.004817 * t - 0.000014 * t2) * Math.Sin(dr * m);
        dl += (0.019993 - 0.000101 * t) * Math.Sin(dr * 2 * m) + 0.000290 * Math.Sin(dr * 3 * m);
        double l = (l0 + dl) * dr;
        l -= Math.PI * 2 * Math.Floor(l / (Math.PI * 2));
        return l;
    }

    private static int GetSunLongitude(int dayNumber, double timeZone)
    {
        return (int)Math.Floor(SunLongitude(dayNumber - 0.5 - timeZone / 24.0) / Math.PI * 6.0);
    }

    private static int GetLunarMonth11(int yy, double timeZone)
    {
        int off = JdFromDate(31, 12, yy) - 2415021;
        int k = (int)Math.Floor(off / 29.530588853);
        int nm = GetNewMoonDay(k, timeZone);
        int sunLong = GetSunLongitude(nm, timeZone);
        if (sunLong >= 9)
        {
            nm = GetNewMoonDay(k - 1, timeZone);
        }
        return nm;
    }

    private static int GetLeapMonthOffset(int a11, double timeZone)
    {
        int k = (int)Math.Floor((a11 - 2415021.076998695) / 29.530588853 + 0.5);
        int last;
        int i = 1;
        int arc = GetSunLongitude(GetNewMoonDay(k + i, timeZone), timeZone);
        do
        {
            last = arc;
            i++;
            arc = GetSunLongitude(GetNewMoonDay(k + i, timeZone), timeZone);
        }
        while (arc != last && i < 14);
        return i - 1;
    }

    public static (int LunarDay, int LunarMonth, int LunarYear, bool IsLeapMonth) ConvertSolar2Lunar(
        int dd, int mm, int yy, double timeZone = VietnamTimeZone)
    {
        int dayNumber = JdFromDate(dd, mm, yy);
        int k = (int)Math.Floor((dayNumber - 2415021.076998695) / 29.530588853);
        int monthStart = GetNewMoonDay(k + 1, timeZone);
        if (monthStart > dayNumber)
        {
            monthStart = GetNewMoonDay(k, timeZone);
        }

        int a11 = GetLunarMonth11(yy, timeZone);
        int b11 = a11;
        int lunarYear;
        if (a11 >= monthStart)
        {
            lunarYear = yy;
            a11 = GetLunarMonth11(yy - 1, timeZone);
        }
        else
        {
            lunarYear = yy + 1;
            b11 = GetLunarMonth11(yy + 1, timeZone);
        }

        int lunarDay = dayNumber - monthStart + 1;
        int diff = (int)Math.Floor((monthStart - a11) / 29.0);
        bool lunarLeap = false;
        int lunarMonth = diff + 11;

        if (b11 - a11 > 365)
        {
            int leapMonthDiff = GetLeapMonthOffset(a11, timeZone);
            if (diff >= leapMonthDiff)
            {
                lunarMonth = diff + 10;
                if (diff == leapMonthDiff)
                {
                    lunarLeap = true;
                }
            }
        }

        if (lunarMonth > 12)
        {
            lunarMonth -= 12;
        }
        if (lunarMonth >= 11 && diff < 4)
        {
            lunarYear -= 1;
        }

        return (lunarDay, lunarMonth, lunarYear, lunarLeap);
    }

    public static DateTime ConvertLunar2Solar(
        int lunarDay, int lunarMonth, int lunarYear, bool isLeapMonth, double timeZone = VietnamTimeZone)
    {
        int a11, b11;
        if (lunarMonth < 11)
        {
            a11 = GetLunarMonth11(lunarYear - 1, timeZone);
            b11 = GetLunarMonth11(lunarYear, timeZone);
        }
        else
        {
            a11 = GetLunarMonth11(lunarYear, timeZone);
            b11 = GetLunarMonth11(lunarYear + 1, timeZone);
        }

        int k = (int)Math.Floor(0.5 + (a11 - 2415021.076998695) / 29.530588853);
        int off = lunarMonth - 11;
        if (off < 0)
        {
            off += 12;
        }

        if (b11 - a11 > 365)
        {
            int leapOff = GetLeapMonthOffset(a11, timeZone);
            int leapMonth = leapOff - 2;
            if (leapMonth < 0)
            {
                leapMonth += 12;
            }
            if (isLeapMonth && lunarMonth != leapMonth)
            {
                throw new ArgumentException($"Năm âm lịch {lunarYear} không có tháng {lunarMonth} nhuận.");
            }
            if (isLeapMonth || off >= leapOff)
            {
                off += 1;
            }
        }

        int monthStart = GetNewMoonDay(k + off, timeZone);
        var (d, m, y) = JdToDate(monthStart + lunarDay - 1);
        return new DateTime(y, m, d);
    }

    public static LunarDate GetLunarDate(DateTime solarDate, double timeZone = VietnamTimeZone)
    {
        int dd = solarDate.Day;
        int mm = solarDate.Month;
        int yy = solarDate.Year;
        int jd = JdFromDate(dd, mm, yy);

        var (lunarDay, lunarMonth, lunarYear, isLeapMonth) = ConvertSolar2Lunar(dd, mm, yy, timeZone);

        // Check if tomorrow is Lunar New Year (1/1) -> today is Giao Thua
        bool isNewYearsEve = false;
        if (lunarMonth == 12 && lunarDay >= 29 && !isLeapMonth)
        {
            var nextDay = solarDate.AddDays(1);
            var nextLunar = ConvertSolar2Lunar(nextDay.Day, nextDay.Month, nextDay.Year, timeZone);
            isNewYearsEve = nextLunar.LunarDay == 1 && nextLunar.LunarMonth == 1 && !nextLunar.IsLeapMonth;
        }

        string yearCanChi = GetYearCanChi(lunarYear);
        string monthCanChi = GetMonthCanChi(lunarMonth, lunarYear);
        string dayCanChi = GetDayCanChi(jd);
        string zodiacAnimal = ZodiacAnimals[Mod(lunarYear + 8, 12)];
        string solarTerm = GetSolarTerm(jd, timeZone);
        string dayElement = GetDayElement(jd);
        string clashingAges = GetClashingAges(jd);
        DayQuality quality = GetDayQuality(lunarMonth, jd);
        string auspiciousHours = GetAuspiciousHours(jd);
        string? holiday = HolidayService.GetHolidayName(solarDate, lunarDay, lunarMonth, isLeapMonth, isNewYearsEve);

        return new LunarDate(
            lunarDay,
            lunarMonth,
            lunarYear,
            isLeapMonth,
            jd,
            yearCanChi,
            monthCanChi,
            dayCanChi,
            zodiacAnimal,
            solarTerm,
            dayElement,
            clashingAges,
            quality,
            auspiciousHours,
            holiday);
    }

    public static string GetDayElement(int jd)
    {
        int can = Mod(jd + 9, 10);
        int chi = Mod(jd + 1, 12);
        int cycleIndex = Mod(6 * can - 5 * chi, 60);
        return NapAmElements[cycleIndex / 2];
    }

    public static string GetClashingAges(int jd)
    {
        int can = Mod(jd + 9, 10);
        int chi = Mod(jd + 1, 12);
        int oppChi = Mod(chi + 6, 12);
        int clashCanMain = Mod(can + 6, 10);
        int clashCanAlt = can % 2 == 0 ? Mod(can + 4, 10) : Mod(can + 8, 10);

        return string.Join(", ",
            $"{Can[clashCanAlt]} {Chi[oppChi]}",
            $"{Can[clashCanMain]} {Chi[oppChi]}",
            $"{Can[clashCanMain]} {Chi[Mod(chi + 2, 12)]}",
            $"{Can[clashCanMain]} {Chi[Mod(chi + 8, 12)]}");
    }

    public static string GetYearCanChi(int lunarYear)
    {
        return $"{Can[Mod(lunarYear + 6, 10)]} {Chi[Mod(lunarYear + 8, 12)]}";
    }

    public static string GetMonthCanChi(int lunarMonth, int lunarYear)
    {
        return $"{Can[Mod(lunarYear * 12 + lunarMonth + 3, 10)]} {Chi[Mod(lunarMonth + 1, 12)]}";
    }

    public static string GetDayCanChi(int jd)
    {
        return $"{Can[Mod(jd + 9, 10)]} {Chi[Mod(jd + 1, 12)]}";
    }

    public static string GetSolarTerm(int jd, double timeZone = VietnamTimeZone)
    {
        // Evaluate at end of local day (noon+12h = midnight end of day) so solar terms starting during the day register on that day
        double lon = SunLongitude(jd + 0.5 - timeZone / 24.0);
        int index = Mod((int)Math.Floor(lon / Math.PI * 12.0), 24);
        return SolarTerms[index];
    }

    public static DayQuality GetDayQuality(int lunarMonth, int jd)
    {
        int monthGroup = Mod(lunarMonth - 1, 6);
        int dayChi = Mod(jd + 1, 12);

        if (Array.IndexOf(HoangDaoDayChiByMonth[monthGroup], dayChi) >= 0)
        {
            return DayQuality.HoangDao;
        }
        if (Array.IndexOf(HacDaoDayChiByMonth[monthGroup], dayChi) >= 0)
        {
            return DayQuality.HacDao;
        }
        return DayQuality.BinhThuong;
    }

    public static string GetAuspiciousHours(int jd)
    {
        int dayChiGroup = Mod(jd + 1, 6);
        int[] hourIndices = AuspiciousHoursByDayChi[dayChiGroup];
        return string.Join(", ", hourIndices.Select(i => ChiHourRanges[i]));
    }

    public static (string CanChi, bool IsHoangDao) GetCurrentHourInfo(DateTime now)
    {
        // 23:00-23:59 belongs to the next day's Tý hour
        DateTime effectiveDate = now.Hour >= 23 ? now.Date.AddDays(1) : now.Date;
        int jd = JdFromDate(effectiveDate.Day, effectiveDate.Month, effectiveDate.Year);
        int hourChi = ((now.Hour + 1) / 2) % 12;
        int dayCan = Mod(jd + 9, 10);
        int hourCan = ((dayCan % 5) * 2 + hourChi) % 10;

        int dayChiGroup = Mod(jd + 1, 6);
        bool isHoangDao = Array.IndexOf(AuspiciousHoursByDayChi[dayChiGroup], hourChi) >= 0;
        return ($"{Can[hourCan]} {Chi[hourChi]}", isHoangDao);
    }

    public static string GetVietnameseDayOfWeek(DayOfWeek dayOfWeek) => dayOfWeek switch
    {
        DayOfWeek.Monday => "Thứ Hai",
        DayOfWeek.Tuesday => "Thứ Ba",
        DayOfWeek.Wednesday => "Thứ Tư",
        DayOfWeek.Thursday => "Thứ Năm",
        DayOfWeek.Friday => "Thứ Sáu",
        DayOfWeek.Saturday => "Thứ Bảy",
        DayOfWeek.Sunday => "Chủ Nhật",
        _ => string.Empty
    };

    public static (DateTime TetSolarDate, string YearCanChi, int DaysRemaining) GetNextTetCountdown(DateTime fromDate)
    {
        DateTime today = fromDate.Date;
        var lunarNow = ConvertSolar2Lunar(today.Day, today.Month, today.Year);
        int targetLunarYear = lunarNow.LunarYear;
        DateTime tet = ConvertLunar2Solar(1, 1, targetLunarYear, isLeapMonth: false);
        if (tet < today)
        {
            targetLunarYear++;
            tet = ConvertLunar2Solar(1, 1, targetLunarYear, isLeapMonth: false);
        }
        return (tet, GetYearCanChi(targetLunarYear), (tet - today).Days);
    }

    public static (DateTime FullMoonSolarDate, int LunarMonth, int DaysRemaining) GetNextFullMoonCountdown(DateTime fromDate)
    {
        DateTime today = fromDate.Date;
        for (int offset = 0; offset <= 32; offset++)
        {
            DateTime probe = today.AddDays(offset);
            var l = ConvertSolar2Lunar(probe.Day, probe.Month, probe.Year);
            if (l.LunarDay == 15)
            {
                return (probe, l.LunarMonth, offset);
            }
        }
        return (today, 1, 0);
    }

    private static int Mod(int value, int modulus)
    {
        int result = value % modulus;
        return result < 0 ? result + modulus : result;
    }
}
