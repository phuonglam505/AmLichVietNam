using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using AmLichDesktop.Models;
using AmLichDesktop.Services;

namespace AmLichUbuntu;

public partial class DateLookupWindow : Window
{
    private readonly Action<DateTime> _onJumpToDate;
    private bool _isLunarToSolar = true;
    private bool _isSyncing = true;
    private DateTime? _resolvedSolarDate;

    public DateLookupWindow()
    {
        _onJumpToDate = _ => { };
        InitializeComponent();
    }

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
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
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

    private IBrush GetAppBrush(string key) =>
        Application.Current is not null && Application.Current.Resources.TryGetValue(key, out object? v) && v is IBrush b
            ? b
            : Brushes.Gray;

    private void UpdateModeTabs()
    {
        var activeBg = GetAppBrush("AccentSoftBrush");
        var normalBg = GetAppBrush("HeaderBgBrush");
        var activeBorder = GetAppBrush("AccentGoldBrush");
        var normalBorder = GetAppBrush("WidgetBorderBrush");

        TabLunarToSolarBtn.Background = _isLunarToSolar ? activeBg : normalBg;
        TabLunarToSolarBtn.BorderBrush = _isLunarToSolar ? activeBorder : normalBorder;
        TabSolarToLunarBtn.Background = !_isLunarToSolar ? activeBg : normalBg;
        TabSolarToLunarBtn.BorderBrush = !_isLunarToSolar ? activeBorder : normalBorder;

        InputPromptLabel.Text = _isLunarToSolar
            ? "Chọn ngày Âm lịch (ngày giỗ, rằm, Tết các năm):"
            : "Chọn ngày Dương lịch cần đổi sang Âm lịch:";
        LeapMonthCheck.IsVisible = _isLunarToSolar;
    }

    private void PerformLookup()
    {
        if (DayCombo.SelectedIndex < 0 || MonthCombo.SelectedIndex < 0 || YearCombo.SelectedItem is not int year)
            return;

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
                DayQuality.HoangDao => "Ngày Hoàng Đạo",
                DayQuality.HacDao => "Ngày Hắc Đạo",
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
            ResultHoursText.IsVisible = true;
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
        ResultHoursText.IsVisible = false;
        JumpToCalendarBtn.IsEnabled = false;
    }

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }

    private void TabLunarToSolar_Click(object? sender, RoutedEventArgs e)
    {
        if (_isLunarToSolar) return;
        _isLunarToSolar = true;
        UpdateModeTabs();
        LoadInitialDate(_resolvedSolarDate ?? DateTime.Today);
        PerformLookup();
    }

    private void TabSolarToLunar_Click(object? sender, RoutedEventArgs e)
    {
        if (!_isLunarToSolar) return;
        _isLunarToSolar = false;
        UpdateModeTabs();
        LoadInitialDate(_resolvedSolarDate ?? DateTime.Today);
        PerformLookup();
    }

    private void DateInput_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (_isSyncing) return;
        PerformLookup();
    }

    private void LeapCheck_Changed(object? sender, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        PerformLookup();
    }

    private void LookupNow_Click(object? sender, RoutedEventArgs e) => PerformLookup();

    private void ResetToday_Click(object? sender, RoutedEventArgs e)
    {
        LoadInitialDate(DateTime.Today);
        PerformLookup();
    }

    private void JumpToCalendar_Click(object? sender, RoutedEventArgs e)
    {
        if (_resolvedSolarDate.HasValue)
        {
            _onJumpToDate(_resolvedSolarDate.Value);
            Close();
        }
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
