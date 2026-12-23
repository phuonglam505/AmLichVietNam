namespace AmLichDesktop.Models;

public enum DayQuality
{
    HoangDao,
    HacDao,
    BinhThuong
}

public sealed record LunarDate(
    int Day,
    int Month,
    int Year,
    bool IsLeapMonth,
    int JulianDay,
    string YearCanChi,
    string MonthCanChi,
    string DayCanChi,
    string ZodiacAnimal,
    string SolarTerm,
    string DayElement,
    string ClashingAges,
    DayQuality Quality,
    string AuspiciousHours,
    string? HolidayName)
{
    public string ShortDisplay
    {
        get
        {
            if (Day == 1)
            {
                return IsLeapMonth ? $"1/{Month}N" : $"1/{Month}";
            }
            return Day.ToString();
        }
    }

    public string MonthName
    {
        get
        {
            string baseName = Month switch
            {
                1 => "Giêng",
                12 => "Chạp",
                _ => Month.ToString()
            };
            return IsLeapMonth ? $"{baseName} (Nhuận)" : baseName;
        }
    }

    public string FullDisplay =>
        $"Ngày {Day} tháng {MonthName} năm {YearCanChi}";

    public string CompactDisplay =>
        IsLeapMonth
            ? $"{Day:00}/{Month:00}N ÂL · {YearCanChi}"
            : $"{Day:00}/{Month:00} ÂL · {YearCanChi}";

    public string QualityDisplay => Quality switch
    {
        DayQuality.HoangDao => "Hoàng Đạo",
        DayQuality.HacDao => "Hắc Đạo",
        _ => "Bình Thường"
    };
}
