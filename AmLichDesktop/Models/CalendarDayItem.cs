using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AmLichDesktop.Models;

public sealed class CalendarDayItem : INotifyPropertyChanged
{
    private bool _isSelected;

    public DateTime SolarDate { get; init; }
    public LunarDate Lunar { get; init; } = null!;
    public bool IsCurrentMonth { get; init; }
    public bool IsToday { get; init; }
    public bool IsSunday => SolarDate.DayOfWeek == DayOfWeek.Sunday;
    public bool IsSaturday => SolarDate.DayOfWeek == DayOfWeek.Saturday;
    public bool IsLunarSpecial => Lunar.Day == 1 || Lunar.Day == 15;
    public bool HasHoliday => !string.IsNullOrEmpty(Lunar.HolidayName);
    public Services.LunarFestivalTier FestivalTier => Services.HolidayService.GetFestivalInfo(SolarDate, Lunar)?.Tier ?? Services.LunarFestivalTier.None;
    public bool IsTetNguyenDan => FestivalTier is Services.LunarFestivalTier.TetNguyenDan or Services.LunarFestivalTier.NationalHoliday;
    public bool IsTraditionalTet => FestivalTier is Services.LunarFestivalTier.TraditionalTet or Services.LunarFestivalTier.VietnamObservance;
    public bool IsHoangDao => Lunar.Quality == DayQuality.HoangDao;
    public bool IsHacDao => Lunar.Quality == DayQuality.HacDao;
    public bool IsRedSolarDay => IsSunday || HasHoliday || IsToday;
    public int ReminderCount { get; init; }
    public bool HasReminders => ReminderCount > 0;
    public IReadOnlyList<string> ReminderTitles { get; init; } = [];
    public string SolarDayText => SolarDate.Day.ToString("00");
    public string LunarDayText => Lunar.ShortDisplay;

    public string CellSubtitleText
    {
        get
        {
            if (!string.IsNullOrEmpty(Lunar.HolidayName))
                return Lunar.HolidayName;
            if (Lunar.Day == 1)
                return "Ngày mồng 1";
            if (Lunar.Day == 15)
                return "Ngày rằm";
            return Lunar.DayCanChi;
        }
    }

    public bool IsSubtitleRed =>
        !string.IsNullOrEmpty(Lunar.HolidayName) || Lunar.Day == 1 || Lunar.Day == 15;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                OnPropertyChanged();
            }
        }
    }

    public string TooltipText
    {
        get
        {
            var lines = new List<string>
            {
                $"Dương lịch: {SolarDate:dd/MM/yyyy}",
                $"Âm lịch: {Lunar.FullDisplay}",
                $"Ngày {Lunar.DayCanChi} · Tháng {Lunar.MonthCanChi} ({Lunar.QualityDisplay})",
                $"Tiết khí: {Lunar.SolarTerm}"
            };

            if (!string.IsNullOrEmpty(Lunar.HolidayName))
            {
                lines.Add($"Sự kiện: {Lunar.HolidayName}");
            }

            if (ReminderTitles.Count > 0)
            {
                lines.Add($"Nhắc việc ({ReminderTitles.Count}):");
                foreach (string title in ReminderTitles.Take(4))
                {
                    lines.Add($" • {title}");
                }
            }

            return string.Join(Environment.NewLine, lines);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
