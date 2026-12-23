using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AmLichDesktop.Services;
using WpfApplication = System.Windows.Application;
using WpfBrush = System.Windows.Media.Brush;

namespace AmLichDesktop;

public partial class DateLookupWindow : Window
{
    private readonly Action<DateTime> _onJumpToDate;
    private bool _isLunarToSolar = true;
    private bool _isSyncing = true;
    private DateTime? _resolvedSolarDate;

    public DateLookupWindow(DateTime initialSolarDate, Action<DateTime> onJumpToDate)
    {
        _onJumpToDate = onJumpToDate;
        InitializeComponent();

        for (int d = 1; d <= 31; d++) DayCombo.Items.Add($"Ngày {d:00}");
        for (int m = 1; m <= 12; m++) MonthCombo.Items.Add($"Tháng {m:00}");
        for (int y = 1900; y <= 2100; y++) YearCombo.Items.Add(y);

        PopulateCountdowns();
        LoadInitialDate(initialSolarDate);
        UpdateModeTabs();
        _isSyncing = false;
        PerformLookup();
    }

    private void PopulateCountdowns()
    {
        DateTime today = DateTime.Today;
        var (tetDate, tetCanChi, tetDays) = LunarCalendarEngine.GetNextTetCountdown(today);
        TetCountdownText.Text = tetDays == 0
            ? $"Hôm nay là Mùng 1 Tết {tetCanChi}!"
            : $"Còn {tetDays} ngày đến Tết Nguyên Đán {tetCanChi}";
        TetDateSubText.Text = $"Mùng 1 Tết: {LunarCalendarEngine.GetVietnameseDayOfWeek(tetDate.DayOfWeek)}, {tetDate:dd/MM/yyyy}";

        var (ramDate, ramMonth, ramDays) = LunarCalendarEngine.GetNextFullMoonCountdown(today);
        FullMoonCountdownText.Text = ramDays == 0
            ? $"Hôm nay là Rằm thg {ramMonth}!"
            : $"Rằm thg {ramMonth}: còn {ramDays} ngày";
        FullMoonSubText.Text = $"{ramDate:dd/MM/yyyy}";
    }

    private void LoadInitialDate(DateTime solarDate)
    {
        _isSyncing = true;
        if (_isLunarToSolar)
        {
            var l = LunarCalendarEngine.GetLunarDate(solarDate);
            DayCombo.SelectedIndex = Math.Clamp(l.Day - 1, 0, 29);
            MonthCombo.SelectedIndex = Math.Clamp(l.Month - 1, 0, 11);
            YearCombo.SelectedItem = Math.Clamp(l.Year, 1900, 2100);
            LeapMonthCheck.IsChecked = l.IsLeapMonth;
        }
        else
        {
            DayCombo.SelectedIndex = Math.Clamp(solarDate.Day - 1, 0, 30);
            MonthCombo.SelectedIndex = Math.Clamp(solarDate.Month - 1, 0, 11);
            YearCombo.SelectedItem = Math.Clamp(solarDate.Year, 1900, 2100);
            LeapMonthCheck.IsChecked = false;
        }
        _isSyncing = false;
    }

    private void UpdateModeTabs()
    {
        var activeBg = (WpfBrush)WpfApplication.Current.Resources["AccentSoftBrush"];
        var normalBg = (WpfBrush)WpfApplication.Current.Resources["HeaderBgBrush"];
        var activeBorder = (WpfBrush)WpfApplication.Current.Resources["AccentGoldBrush"];
        var normalBorder = (WpfBrush)WpfApplication.Current.Resources["WidgetBorderBrush"];

        TabLunarToSolarBtn.Background = _isLunarToSolar ? activeBg : normalBg;
        TabLunarToSolarBtn.BorderBrush = _isLunarToSolar ? activeBorder : normalBorder;
        TabSolarToLunarBtn.Background = !_isLunarToSolar ? activeBg : normalBg;
        TabSolarToLunarBtn.BorderBrush = !_isLunarToSolar ? activeBorder : normalBorder;

        InputPromptLabel.Text = _isLunarToSolar
            ? "Chọn ngày Âm lịch (ví dụ ngày giỗ, ngày rằm, Tết các năm):"
            : "Chọn ngày Dương lịch cần đổi sang Âm lịch:";
        LeapMonthCheck.Visibility = _isLunarToSolar ? Visibility.Visible : Visibility.Collapsed;
    }

    private void PerformLookup()
    {
        if (DayCombo.SelectedIndex < 0 || MonthCombo.SelectedIndex < 0 || YearCombo.SelectedItem is not int year)
        {
            return;
        }

        int day = DayCombo.SelectedIndex + 1;
        int month = MonthCombo.SelectedIndex + 1;
        bool isLeap = LeapMonthCheck.IsChecked == true;

        try
        {
            DateTime solar;
            if (_isLunarToSolar)
            {
                if (day > 30)
                {
                    ShowError("Tháng Âm lịch chỉ có tối đa 30 ngày.");
                    return;
                }
                solar = LunarCalendarEngine.ConvertLunar2Solar(day, month, year, isLeap);
                // Verify round-trip (handles 29-day lunar months cleanly if user picked day 30)
                var check = LunarCalendarEngine.ConvertSolar2Lunar(solar.Day, solar.Month, solar.Year);
                if (check.LunarDay != day || check.LunarMonth != month)
                {
                    ShowError($"Tháng {month}{(isLeap ? " nhuận" : "")} năm {year} Âm lịch chỉ có 29 ngày.");
                    return;
                }
            }
            else
            {
                int maxDay = DateTime.DaysInMonth(year, month);
                if (day > maxDay)
                {
                    ShowError($"Tháng {month}/{year} Dương lịch chỉ có {maxDay} ngày.");
                    return;
                }
                solar = new DateTime(year, month, day);
            }

            _resolvedSolarDate = solar;
            var lunar = LunarCalendarEngine.GetLunarDate(solar);
            string weekday = LunarCalendarEngine.GetVietnameseDayOfWeek(solar.DayOfWeek);
            string qualityText = lunar.Quality switch
            {
                Models.DayQuality.HoangDao => "Ngày Hoàng Đạo",
                Models.DayQuality.HacDao => "Ngày Hắc Đạo",
                _ => "Ngày bình thường"
            };

            if (_isLunarToSolar)
            {
                ResultMainText.Text = $"Dương lịch: {weekday}, {solar:dd/MM/yyyy}";
                ResultSubText.Text = $"Âm lịch: Ngày {lunar.Day} tháng {lunar.MonthName} năm {lunar.YearCanChi}";
            }
            else
            {
                ResultMainText.Text = $"Âm lịch: Ngày {lunar.Day} tháng {lunar.MonthName} năm {lunar.YearCanChi}";
                ResultSubText.Text = $"Dương lịch: {weekday}, {solar:dd/MM/yyyy}";
            }

            string holidayPart = !string.IsNullOrWhiteSpace(lunar.HolidayName) ? $" · {lunar.HolidayName}" : string.Empty;
            ResultDetailText.Text = $"Ngày {lunar.DayCanChi} · Tháng {lunar.MonthCanChi} · Mệnh {lunar.DayElement} ({qualityText}){holidayPart}";
            ResultHoursText.Text = $"Giờ hoàng đạo: {lunar.AuspiciousHours}";
            ResultHoursText.Visibility = Visibility.Visible;
            JumpToCalendarBtn.IsEnabled = true;
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private void ShowError(string message)
    {
        _resolvedSolarDate = null;
        ResultMainText.Text = "Không hợp lệ";
        ResultSubText.Text = message;
        ResultDetailText.Text = string.Empty;
        ResultHoursText.Visibility = Visibility.Collapsed;
        JumpToCalendarBtn.IsEnabled = false;
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            try { DragMove(); } catch (InvalidOperationException) { }
        }
    }

    private void TabLunarToSolar_Click(object sender, RoutedEventArgs e)
    {
        if (_isLunarToSolar) return;
        _isLunarToSolar = true;
        UpdateModeTabs();
        LoadInitialDate(_resolvedSolarDate ?? DateTime.Today);
        PerformLookup();
    }

    private void TabSolarToLunar_Click(object sender, RoutedEventArgs e)
    {
        if (!_isLunarToSolar) return;
        _isLunarToSolar = false;
        UpdateModeTabs();
        LoadInitialDate(_resolvedSolarDate ?? DateTime.Today);
        PerformLookup();
    }

    private void DateInput_SelectionChanged(object sender, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        PerformLookup();
    }

    private void LookupNow_Click(object sender, RoutedEventArgs e) => PerformLookup();

    private void ResetToday_Click(object sender, RoutedEventArgs e)
    {
        LoadInitialDate(DateTime.Today);
        PerformLookup();
    }

    private void JumpToCalendar_Click(object sender, RoutedEventArgs e)
    {
        if (_resolvedSolarDate.HasValue)
        {
            _onJumpToDate(_resolvedSolarDate.Value);
            Close();
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
