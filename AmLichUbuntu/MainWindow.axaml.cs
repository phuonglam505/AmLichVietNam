using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AmLichDesktop.Models;
using AmLichDesktop.Services;
using AmLichUbuntu.Services;

namespace AmLichUbuntu;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly ReminderService _reminderService;
    private readonly DispatcherTimer _tickTimer;
    private readonly DispatcherTimer _weatherTimer;
    private readonly DispatcherTimer _positionSaveTimer;
    private readonly List<ReminderAlertWindow> _activeAlerts = [];
    private TrayIcon? _trayIcon;
    private NativeMenuItem? _trayDndItem;

    private DateTime _currentToday;
    private LunarDate _cachedTodayLunar = null!;
    private DateTime _displayedMonth;
    private DateTime _selectedDate;
    private DateTime _circleMiniMonth;

    private ReminderCalendarType _newReminderCalendarType = ReminderCalendarType.Solar;
    private ReminderRecurrence _newReminderRecurrence = ReminderRecurrence.None;
    private string? _editingReminderId;

    private WeatherInfo? _lastWeather;
    private bool _isForecastExpanded;
    private CancellationTokenSource? _weatherCts;
    private SettingsWindow? _settingsWindow;
    private DateLookupWindow? _lookupWindow;
    private UbuntuCelebrationOverlay? _celebrationOverlay;
    private UpdatePromptWindow? _updatePromptWindow;
    private string? _lastAutoCelebrationSlotKey;
    private DateTime _lastAutoUpdateCheckUtc = DateTime.MinValue;

    private int _activeBackgroundIndex = 1;
    private int _loadedBackgroundIndex = -1;
    private bool _monthCombosInitialized;
    private bool _isExiting;
    private bool _positionTrackingEnabled;
    private bool _userStartedDrag;
    private bool _hasPendingPositionSave;
    private Size _lastClipSize;

    // Circular Analog Clock elements (reused in-place so zero allocations on minute ticks)
    private Polygon? _circleHourHand;
    private Polygon? _circleMinuteHand;
    private RotateTransform? _circleHourRotate;
    private RotateTransform? _circleMinuteRotate;

    public AppSettings CurrentSettings => _settings;
    public int ActiveBackgroundIndex => _activeBackgroundIndex;
    public IReadOnlyList<ReminderItem> GetAllRemindersSnapshot() => _reminderService.AllReminders;

    public MainWindow()
    {
        InitializeComponent();

        _settings = LinuxSettingsService.Load();
        _reminderService = new ReminderService(customFolder: _settings.CustomRemindersFolder);
        _reminderService.ExternalChangeDetected += () => Dispatcher.UIThread.Post(() =>
        {
            BuildCalendarMonth();
            UpdateSelectedDayDetails(_selectedDate);
        });

        _currentToday = DateTime.Today;
        _cachedTodayLunar = LunarCalendarEngine.GetLunarDate(_currentToday);
        _selectedDate = _currentToday;
        _displayedMonth = new DateTime(_currentToday.Year, _currentToday.Month, 1);
        _circleMiniMonth = _displayedMonth;

        // Minute-aligned low-CPU timer (fires right after :00 each minute instead of every 5s)
        _tickTimer = new DispatcherTimer();
        _tickTimer.Tick += TickTimer_Tick;
        ScheduleNextMinuteTick();

        _weatherTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(30) };
        _weatherTimer.Tick += async (_, _) => await RefreshWeatherAsync(forceResolveLocation: false);

        _positionSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _positionSaveTimer.Tick += (_, _) =>
        {
            _positionSaveTimer.Stop();
            FlushWindowPositionSave();
        };

        if (_settings.Left.HasValue && _settings.Top.HasValue)
        {
            Position = new PixelPoint(
                (int)Math.Round(_settings.Left.Value),
                (int)Math.Round(_settings.Top.Value));
        }

        Opened += MainWindow_Opened;
        Closing += MainWindow_Closing;
        PositionChanged += MainWindow_PositionChanged;
        MainCard.SizeChanged += MainCard_SizeChanged;

        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownRequested += (_, _) => FlushWindowPositionSave(forceCurrentPosition: true);
        }

        InitializeTimePickers();
        BuildCircularAnalogClockFace();
        ApplySettingsToUi();
        InitializeActiveBackground();
        WeatherIconHost.Content = UbuntuWeatherIconFactory.CreateIcon(2, isDay: true);
        CircleWeatherIconHost.Content = UbuntuWeatherIconFactory.CreateIcon(2, isDay: true);
        BuildCalendarMonth();
        UpdateSelectedDayDetails(_selectedDate);
        UpdateLiveClock();
        UpdateReminderFormSelectors();

        // Keep IBus-Bamboo / Unikey Vietnamese IME safe on ALL TextBoxes
        UbuntuImeHelper.Attach(ReminderTitleBox);
        UbuntuImeHelper.Attach(CircleRemTitleBox);
    }

    private void ScheduleNextMinuteTick()
    {
        _tickTimer.Stop();
        DateTime now = DateTime.Now;
        int msUntilNextMinute = Math.Max(500, (60 - now.Second) * 1000 - now.Millisecond + 250);
        _tickTimer.Interval = TimeSpan.FromMilliseconds(msUntilNextMinute);
        _tickTimer.Start();
    }

    private void InitializeTimePickers()
    {
        // Hours prioritize 07..23, then 00..06, then "--" (no specific time)
        string[] hours =
        [
            "07", "08", "09", "10", "11", "12", "13", "14", "15", "16", "17", "18",
            "19", "20", "21", "22", "23", "00", "01", "02", "03", "04", "05", "06", "--"
        ];
        foreach (string h in hours)
        {
            ReminderHourCombo.Items.Add(h);
            CircleHourCombo.Items.Add(h);
            CulturalHourCombo.Items.Add(h);
        }

        for (int m = 0; m < 60; m++)
        {
            string mm = m.ToString("00");
            ReminderMinuteCombo.Items.Add(mm);
            CircleMinuteCombo.Items.Add(mm);
            CulturalMinuteCombo.Items.Add(mm);
        }

        ResetTimePickersToDefault();
    }

    private void ResetTimePickersToDefault()
    {
        ReminderHourCombo.SelectedItem = "07";
        ReminderMinuteCombo.SelectedItem = "00";
        CircleHourCombo.SelectedItem = "07";
        CircleMinuteCombo.SelectedItem = "00";
        CulturalHourCombo.SelectedItem = "07";
        CulturalMinuteCombo.SelectedItem = "00";
    }

    private static string? ReadSelectedTime(ComboBox hourCombo, ComboBox minuteCombo)
    {
        string h = hourCombo.SelectedItem?.ToString() ?? "--";
        if (h == "--" || !int.TryParse(h, out int hh)) return null;
        string m = minuteCombo.SelectedItem?.ToString() ?? "00";
        int mm = int.TryParse(m, out int parsedM) ? Math.Clamp(parsedM, 0, 59) : 0;
        return $"{hh:00}:{mm:00}";
    }

    private static void SetTimePickers(ComboBox hourCombo, ComboBox minuteCombo, string? remindTime)
    {
        if (!string.IsNullOrWhiteSpace(remindTime) && ReminderService.TryParseTime(remindTime, out TimeSpan ts))
        {
            hourCombo.SelectedItem = $"{ts.Hours:00}";
            minuteCombo.SelectedItem = $"{ts.Minutes:00}";
        }
        else
        {
            hourCombo.SelectedItem = "--";
            minuteCombo.SelectedItem = "00";
        }
    }

    private void SetupTrayIcon()
    {
        try
        {
            using var iconStream = AssetLoader.Open(new Uri("avares://AmLichUbuntu/Assets/app-logo.png"));
            var menu = new NativeMenu();

            var toggleItem = new NativeMenuItem("Ẩn / Hiện Âm Lịch");
            toggleItem.Click += (_, _) => { if (IsVisible) Hide(); else { Show(); Activate(); } };

            var lookupItem = new NativeMenuItem("Tra cứu Âm ↔ Dương...");
            lookupItem.Click += (_, _) => OpenDateLookupWindow();

            var todayItem = new NativeMenuItem("Về ngày hôm nay");
            todayItem.Click += (_, _) => { if (!IsVisible) Show(); JumpToToday(); };

            var effectsSub = new NativeMenu();
            var fxTet = new NativeMenuItem("Pháo hoa Tết Nguyên Đán");
            fxTet.Click += (_, _) => TriggerDesktopCelebration(UbuntuCelebrationMode.TetFireworks, 18.0);
            var fx304 = new NativeMenuItem("Pháo hoa 30/4 & 2/9");
            fx304.Click += (_, _) => TriggerDesktopCelebration(UbuntuCelebrationMode.Reunification30AprilFireworks, 18.0);
            var fxMid = new NativeMenuItem("Rằm Trung Thu");
            fxMid.Click += (_, _) => TriggerDesktopCelebration(UbuntuCelebrationMode.MidAutumnMoonLanterns, 20.0);
            var fxXmas = new NativeMenuItem("Giáng Sinh (Noel)");
            fxXmas.Click += (_, _) => TriggerDesktopCelebration(UbuntuCelebrationMode.ChristmasSnowfall, 20.0);
            var fxStop = new NativeMenuItem("Dừng hiệu ứng");
            fxStop.Click += (_, _) => StopDesktopCelebration();
            effectsSub.Add(fxTet);
            effectsSub.Add(fx304);
            effectsSub.Add(fxMid);
            effectsSub.Add(fxXmas);
            effectsSub.Add(new NativeMenuItemSeparator());
            effectsSub.Add(fxStop);
            var effectsRoot = new NativeMenuItem("Hiệu ứng lễ hội") { Menu = effectsSub };

            _trayDndItem = new NativeMenuItem(_settings.DoNotDisturbMode ? "✓ Không làm phiền (Đang bật)" : "Không làm phiền");
            _trayDndItem.Click += (_, _) => ToggleDndMode();

            var settingsItem = new NativeMenuItem("Cài đặt...");
            settingsItem.Click += (_, _) => OpenSettingsWindow();

            var updateItem = new NativeMenuItem("Kiểm tra cập nhật...");
            updateItem.Click += (_, _) => _ = CheckForUpdatesAsync(manualTrigger: true);

            var exitItem = new NativeMenuItem("Thoát Âm Lịch");
            exitItem.Click += (_, _) => ExitApplication();

            menu.Add(toggleItem);
            menu.Add(lookupItem);
            menu.Add(todayItem);
            menu.Add(new NativeMenuItemSeparator());
            menu.Add(effectsRoot);
            menu.Add(_trayDndItem);
            menu.Add(settingsItem);
            menu.Add(updateItem);
            menu.Add(new NativeMenuItemSeparator());
            menu.Add(exitItem);

            _trayIcon = new TrayIcon
            {
                Icon = new WindowIcon(iconStream),
                Menu = menu,
                IsVisible = true
            };
            _trayIcon.Clicked += (_, _) => { if (IsVisible) Hide(); else { Show(); Activate(); } };
            UpdateTrayTooltip();
        }
        catch { }
    }

    private void UpdateTrayTooltip()
    {
        if (_trayIcon is null) return;
        string m = _cachedTodayLunar.IsLeapMonth ? $"{_cachedTodayLunar.Month}N" : _cachedTodayLunar.Month.ToString();
        string dndTag = _settings.DoNotDisturbMode ? " [Im lặng]" : string.Empty;
        _trayIcon.ToolTipText = $"Âm lịch: {_cachedTodayLunar.Day}/{m} {_cachedTodayLunar.YearCanChi} · DL: {_currentToday:dd/MM/yyyy}{dndTag}";
    }

    private void MainWindow_Opened(object? sender, EventArgs e)
    {
        RestoreWindowPosition();
        SetupTrayIcon();
        CheckDueReminders();
        CheckAutoCelebrationSchedule();
        if (_settings.AutoCheckUpdates)
        {
            DispatcherTimer.RunOnce(() => _ = CheckForUpdatesAsync(manualTrigger: false), TimeSpan.FromSeconds(15));
        }
        if (ModeUsesWeather(_settings.DisplayMode))
        {
            _ = RefreshWeatherAsync(forceResolveLocation: false);
        }
    }

    private void MainWindow_Closing(object? sender, WindowClosingEventArgs e)
    {
        FlushWindowPositionSave(forceCurrentPosition: true);

        if (!_isExiting)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        _tickTimer.Stop();
        _weatherTimer.Stop();
        _positionSaveTimer.Stop();
        _weatherCts?.Cancel();
        _weatherCts?.Dispose();
        _settingsWindow?.Close();
        _lookupWindow?.Close();
        _updatePromptWindow?.Close();
        StopDesktopCelebration();
        foreach (var alert in _activeAlerts.ToList()) alert.ForceClose();
        _activeAlerts.Clear();
        _reminderService.Dispose();
        if (_trayIcon is not null)
        {
            _trayIcon.IsVisible = false;
            _trayIcon.Dispose();
        }
    }

    private void MainWindow_PositionChanged(object? sender, PixelPointEventArgs e)
    {
        if (!_positionTrackingEnabled || !IsVisible) return;

        _settings.Left = e.Point.X;
        _settings.Top = e.Point.Y;
        _hasPendingPositionSave = true;

        _positionSaveTimer.Stop();
        _positionSaveTimer.Start();
    }

    private void MainCard_SizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (Math.Abs(e.NewSize.Width - _lastClipSize.Width) > 0.5 || Math.Abs(e.NewSize.Height - _lastClipSize.Height) > 0.5)
        {
            _lastClipSize = e.NewSize;
            ApplyShapeGeometryAndFrame();
        }
    }

    private void FlushWindowPositionSave(bool forceCurrentPosition = false)
    {
        if (forceCurrentPosition && _positionTrackingEnabled && IsVisible)
        {
            _settings.Left = Position.X;
            _settings.Top = Position.Y;
            _hasPendingPositionSave = true;
        }

        if (_hasPendingPositionSave)
        {
            _hasPendingPositionSave = false;
            LinuxSettingsService.Save(_settings);
        }
    }

    private void RestoreWindowPosition()
    {
        _positionTrackingEnabled = false;
        _userStartedDrag = false;

        PixelPoint target;
        bool shouldPersistDefault = false;

        if (_settings.Left.HasValue && _settings.Top.HasValue)
        {
            target = ClampPositionToVisibleScreens(new PixelPoint(
                (int)Math.Round(_settings.Left.Value),
                (int)Math.Round(_settings.Top.Value)));
        }
        else
        {
            target = ComputeDefaultPosition();
            shouldPersistDefault = true;
        }

        if (Position == target)
            Position = new PixelPoint(target.X + 1, target.Y);
        Position = target;

        DispatcherTimer.RunOnce(() =>
        {
            if (!_userStartedDrag && IsVisible && Position != target) Position = target;
        }, TimeSpan.FromMilliseconds(150));

        DispatcherTimer.RunOnce(() =>
        {
            if (!_userStartedDrag && IsVisible && Position != target) Position = target;
        }, TimeSpan.FromMilliseconds(380));

        DispatcherTimer.RunOnce(() =>
        {
            _positionTrackingEnabled = true;
            if (shouldPersistDefault && !_userStartedDrag) SaveWindowPosition();
        }, TimeSpan.FromMilliseconds(480));
    }

    private int _blocProverbExtraOffset;
    private bool _wasFestiveVisualActive;

    private static bool IsCulturalShape(WidgetShapeStyle shape) =>
        shape is WidgetShapeStyle.TearOffBloc or WidgetShapeStyle.VerticalScroll or WidgetShapeStyle.MoonPhase;

    private double GetExpectedCardWidth() => _settings.ShapeStyle switch
    {
        WidgetShapeStyle.HorizontalWide => 548,
        WidgetShapeStyle.CircularMedallion => 360,
        WidgetShapeStyle.TearOffBloc => 344,
        WidgetShapeStyle.VerticalScroll => 216,
        WidgetShapeStyle.MoonPhase => 362,
        _ => 376
    } * GetSizeScaleFactor();

    private double GetSizeScaleFactor() => _settings.SizeScale switch
    {
        WidgetSizeScale.Small => 0.88,
        WidgetSizeScale.Large => 1.12,
        _ => 1.0
    };

    private PixelPoint ComputeDefaultPosition()
    {
        var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
        if (screen is null) return new PixelPoint(80, 60);
        var wa = screen.WorkingArea;
        double scale = screen.Scaling > 0 ? screen.Scaling : 1.0;
        int w = (int)Math.Round((GetExpectedCardWidth() + 20) * scale);
        int margin = (int)Math.Round(20 * scale);
        return new PixelPoint(Math.Max(wa.X, wa.Right - w - margin), wa.Y + margin);
    }

    private PixelPoint ClampPositionToVisibleScreens(PixelPoint desired)
    {
        var allScreens = Screens.All;
        if (allScreens.Count == 0) return desired;

        foreach (var screen in allScreens)
        {
            var b = screen.Bounds;
            double scale = screen.Scaling > 0 ? screen.Scaling : 1.0;
            int w = (int)Math.Round((GetExpectedCardWidth() + 20) * scale);
            int minVisible = (int)Math.Round(60 * scale);
            if (desired.X + w >= b.X + minVisible &&
                desired.X <= b.Right - minVisible &&
                desired.Y >= b.Y &&
                desired.Y <= b.Bottom - minVisible)
            {
                return desired;
            }
        }

        var primary = Screens.Primary ?? allScreens[0];
        var wa = primary.WorkingArea;
        double pScale = primary.Scaling > 0 ? primary.Scaling : 1.0;
        int pw = (int)Math.Round((GetExpectedCardWidth() + 20) * pScale);
        int maxX = Math.Max(wa.X, wa.Right - pw);
        int maxY = Math.Max(wa.Y, wa.Bottom - (int)Math.Round(120 * pScale));
        return new PixelPoint(Math.Clamp(desired.X, wa.X, maxX), Math.Clamp(desired.Y, wa.Y, maxY));
    }

    public void ResetToDefaultPosition()
    {
        _userStartedDrag = true;
        _positionTrackingEnabled = true;
        Position = ComputeDefaultPosition();
        SaveWindowPosition();
    }

    private void SaveWindowPosition()
    {
        _settings.Left = Position.X;
        _settings.Top = Position.Y;
        _hasPendingPositionSave = false;
        LinuxSettingsService.Save(_settings);
    }

    private void WidgetSurface_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_settings.IsPositionLocked) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (e.Source is Visual v && IsInteractiveOrFormVisual(v)) return;

        _userStartedDrag = true;
        _positionTrackingEnabled = true;
        BeginMoveDrag(e);
    }

    private bool IsInteractiveOrFormVisual(Visual? visual)
    {
        while (visual is not null)
        {
            if (ReferenceEquals(visual, AddReminderForm) ||
                ReferenceEquals(visual, CircleReminderOverlay) ||
                ReferenceEquals(visual, CircleMiniCalendarPanel))
                return true;

            if (visual is Button or TextBox or CheckBox or ComboBox or ComboBoxItem or Slider
                or Avalonia.Controls.Primitives.ScrollBar
                or Avalonia.Controls.Presenters.TextPresenter)
                return true;

            if (visual is StyledElement se && se.TemplatedParent is Button or TextBox or CheckBox or ComboBox or Slider)
                return true;

            visual = visual.GetVisualParent();
        }
        return false;
    }

    private IBrush GetWidgetBrush(string key)
    {
        if (Resources.TryGetValue(key, out object? val) && val is IBrush b) return b;
        if (Application.Current is not null && Application.Current.Resources.TryGetValue(key, out object? appVal) && appVal is IBrush ab) return ab;
        return Brushes.White;
    }

    private static bool ModeUsesWeather(WidgetDisplayMode mode) =>
        mode is WidgetDisplayMode.ClockRemindersAndWeather or WidgetDisplayMode.FullCalendar;

    private void InitializeActiveBackground()
    {
        _activeBackgroundIndex = _settings.BackgroundMode == WidgetBackgroundMode.Fixed
            ? Math.Clamp(_settings.FixedBackgroundIndex, 1, UbuntuBackgroundService.TotalCount)
            : UbuntuBackgroundService.PickRandomIndex();
        ApplyBackgroundVisual();
    }

    private void ApplyBackgroundVisual()
    {
        if (_settings.BackgroundMode == WidgetBackgroundMode.None)
        {
            WallpaperLayer.IsVisible = false;
            WallpaperScrimLayer.IsVisible = false;
            WallpaperImage.Source = null;
            QuickShuffleBgButton.IsVisible = false;
            _loadedBackgroundIndex = -1;
            return;
        }

        int target = _settings.BackgroundMode == WidgetBackgroundMode.Fixed
            ? Math.Clamp(_settings.FixedBackgroundIndex, 1, UbuntuBackgroundService.TotalCount)
            : Math.Clamp(_activeBackgroundIndex, 1, UbuntuBackgroundService.TotalCount);
        _activeBackgroundIndex = target;

        if (_loadedBackgroundIndex != target || WallpaperImage.Source is null)
        {
            var bmp = UbuntuBackgroundService.LoadBitmap(target);
            if (bmp is null)
            {
                WallpaperLayer.IsVisible = false;
                WallpaperScrimLayer.IsVisible = false;
                QuickShuffleBgButton.IsVisible = false;
                return;
            }
            WallpaperImage.Source = bmp;
            _loadedBackgroundIndex = target;
        }

        double bgOp = Math.Clamp(_settings.BackgroundOpacity, 0.15, 0.85);
        WallpaperLayer.Opacity = bgOp;
        WallpaperScrimLayer.Opacity = Math.Clamp(0.75 - bgOp * 0.55, 0.20, 0.65) * Math.Clamp(_settings.Opacity, 0.0, 1.0);
        WallpaperLayer.IsVisible = true;
        WallpaperScrimLayer.IsVisible = true;
        QuickShuffleBgButton.IsVisible = true;
    }

    // =========================================================================
    // CIRCULAR ANALOG CLOCK (ROMAN NUMERALS + HOUR/MINUTE HANDS BEHIND TEXT)
    // =========================================================================

    private void BuildCircularAnalogClockFace()
    {
        CircleClockCanvas.Children.Clear();
        const double size = 360.0;
        const double cx = size / 2.0;
        const double cy = size / 2.0;

        string[] romans = ["XII", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI"];
        for (int i = 0; i < 12; i++)
        {
            double rad = (i * 30.0 - 90.0) * Math.PI / 180.0;
            bool cardinal = i % 3 == 0;
            double rNum = 152.0;
            var tb = new TextBlock
            {
                Text = romans[i],
                FontSize = cardinal ? 13.5 : 10.5,
                FontWeight = cardinal ? FontWeight.Bold : FontWeight.SemiBold,
                FontFamily = new FontFamily("Georgia, Liberation Serif, DejaVu Serif, serif"),
                Opacity = cardinal ? 0.34 : 0.23,
                Tag = "RomanNumeral",
                Width = 30,
                TextAlignment = TextAlignment.Center
            };
            Canvas.SetLeft(tb, cx + Math.Cos(rad) * rNum - 15);
            Canvas.SetTop(tb, cy + Math.Sin(rad) * rNum - 8);
            CircleClockCanvas.Children.Add(tb);
        }

        // Hour hand (tapered needle centered on 180,180)
        _circleHourRotate = new RotateTransform(0);
        _circleHourHand = new Polygon
        {
            Points = [new Point(cx - 4.2, cy + 16), new Point(cx - 1.6, cy - 84), new Point(cx, cy - 92), new Point(cx + 1.6, cy - 84), new Point(cx + 4.2, cy + 16)],
            Opacity = 0.24,
            RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            RenderTransform = _circleHourRotate
        };
        // Set explicit origin around (180,180) via TransformGroup since Polygon bounds vary
        _circleHourHand.RenderTransformOrigin = RelativePoint.TopLeft;
        CircleClockCanvas.Children.Add(_circleHourHand);

        // Minute hand (longer slender needle)
        _circleMinuteRotate = new RotateTransform(0);
        _circleMinuteHand = new Polygon
        {
            Points = [new Point(cx - 2.8, cy + 20), new Point(cx - 1.1, cy - 122), new Point(cx, cy - 132), new Point(cx + 1.1, cy - 122), new Point(cx + 2.8, cy + 20)],
            Opacity = 0.22,
            RenderTransformOrigin = RelativePoint.TopLeft,
            RenderTransform = _circleMinuteRotate
        };
        CircleClockCanvas.Children.Add(_circleMinuteHand);

        // Center pivot ring
        var hub = new Ellipse
        {
            Width = 10,
            Height = 10,
            Opacity = 0.34,
            Tag = "ClockHub"
        };
        Canvas.SetLeft(hub, cx - 5);
        Canvas.SetTop(hub, cy - 5);
        CircleClockCanvas.Children.Add(hub);

        RefreshCircularClockColors();
        UpdateCircularClockHands(DateTime.Now);
    }

    private void RefreshCircularClockColors()
    {
        IBrush accent = GetWidgetBrush("FrameMetallicBrush");
        foreach (var child in CircleClockCanvas.Children)
        {
            if (child is TextBlock tb) tb.Foreground = accent;
            else if (child is Ellipse ell) ell.Fill = accent;
        }
        if (_circleHourHand is not null) _circleHourHand.Fill = accent;
        if (_circleMinuteHand is not null) _circleMinuteHand.Fill = accent;
    }

    private void UpdateCircularClockHands(DateTime now)
    {
        if (_circleHourHand is null || _circleMinuteHand is null) return;
        double hourAngle = ((now.Hour % 12) + now.Minute / 60.0) * 30.0;
        double minAngle = now.Minute * 6.0;

        _circleHourHand.RenderTransform = new RotateTransform(hourAngle, 180, 180);
        _circleMinuteHand.RenderTransform = new RotateTransform(minAngle, 180, 180);
    }

    // =========================================================================
    // APPLY SETTINGS / SHAPE / MODE / FRAME / FONT / SCALE
    // =========================================================================

    private void ApplySettingsToUi(bool syncSettingsWindow = true)
    {
        // Guard invalid combinations (e.g. Circular Medallion only supports Compact & Weather, not Square frame)
        if (_settings.ShapeStyle == WidgetShapeStyle.CircularMedallion)
        {
            if (_settings.DisplayMode is WidgetDisplayMode.FullCalendar or WidgetDisplayMode.AuspiciousInfo)
                _settings.DisplayMode = WidgetDisplayMode.ClockRemindersAndWeather;
            if (_settings.FrameStyle == WidgetFrameStyle.SharpMinimal)
                _settings.FrameStyle = WidgetFrameStyle.ClassicDouble;
        }

        bool hasWallpaper = _settings.BackgroundMode != WidgetBackgroundMode.None;
        double surfaceOp = Math.Clamp(_settings.Opacity, 0.0, 1.0);
        double textOp = Math.Clamp(_settings.TextOpacity, 0.25, 1.0);

        if (Application.Current is not null)
        {
            UbuntuThemeService.ApplyTheme(Application.Current.Resources, _settings.Theme, hasWallpaper);
            UbuntuThemeService.ApplyWidgetOpacityOverrides(Resources, Application.Current.Resources, surfaceOp, textOp);
        }

        AppLogoBorder.Opacity = textOp;
        WeatherIconHost.Opacity = textOp;
        CircleWeatherIconHost.Opacity = textOp;
        Topmost = _settings.LayerMode == WidgetLayerMode.AlwaysOnTop;

        // Clean uniform scaling (Small 88% / Medium 100% / Large 112%) via LayoutTransformControl
        double scale = GetSizeScaleFactor();
        RootScaleHost.LayoutTransform = Math.Abs(scale - 1.0) < 0.001 ? null : new ScaleTransform(scale, scale);

        ApplyDisplayModeLayout();
        ApplyRemindersCollapsedVisual();
        ApplyBackgroundVisual();
        ApplyShapeGeometryAndFrame();
        ApplyFontStyle();
        RefreshCircularClockColors();
        RefreshVectorIcons();
        SyncDndVisuals();

        DragGripIcon.Opacity = _settings.IsPositionLocked ? 0.16 : 0.55;
        CtxLockItem.Header = _settings.IsPositionLocked ? "Mở khóa vị trí kéo thả" : "Khóa vị trí kéo thả";

        if (syncSettingsWindow) _settingsWindow?.SyncFromSettings(_settings);
    }

    private void SyncDndVisuals()
    {
        DndStatusBadge.IsVisible = _settings.DoNotDisturbMode;
        CtxDndItem.Header = _settings.DoNotDisturbMode ? "✓ Không làm phiền (Đang bật)" : "Chế độ Không làm phiền";
        if (_trayDndItem is not null)
            _trayDndItem.Header = _settings.DoNotDisturbMode ? "✓ Không làm phiền (Đang bật)" : "Không làm phiền";
        UpdateTrayTooltip();
    }

    private void RefreshVectorIcons()
    {
        var secondary = GetWidgetBrush("TextSecondaryBrush");
        var muted = GetWidgetBrush("TextMutedBrush");
        var accent = GetWidgetBrush("AccentGoldBrush");

        DragGripIcon.Content = UbuntuIconFactory.Create(UbuntuIconKind.DragGrip, 13, muted);
        LookupHeaderButton.Content = UbuntuIconFactory.Create(UbuntuIconKind.Search, 13.5, secondary);
        QuickShuffleBgButton.Content = UbuntuIconFactory.Create(UbuntuIconKind.ShuffleBg, 14, secondary);
        LockButton.Content = UbuntuIconFactory.Create(
            _settings.IsPositionLocked ? UbuntuIconKind.LockClosed : UbuntuIconKind.LockOpen,
            14, _settings.IsPositionLocked ? accent : secondary);

        bool showMonth = _settings.IsBlocMonthExpanded;
        ToggleMonthCardButton.Content = UbuntuIconFactory.Create(
            showMonth ? UbuntuIconKind.ChevronUp : UbuntuIconKind.ChevronDown, 14, secondary);

        SettingsButton.Content = UbuntuIconFactory.Create(UbuntuIconKind.Settings, 14, secondary);
        HideButton.Content = UbuntuIconFactory.Create(UbuntuIconKind.Minimize, 14, secondary);

        PrevDayButton.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronLeft, 15, secondary);
        NextDayButton.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronRight, 15, secondary);
        PrevMonthButton.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronLeft, 13, secondary);
        NextMonthButton.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronRight, 13, secondary);

        WeatherLocateButton.Content = UbuntuIconFactory.Create(UbuntuIconKind.Locate, 13.5, secondary);
        WeatherRefreshButton.Content = UbuntuIconFactory.Create(UbuntuIconKind.Refresh, 13, secondary);

        RemindersBellIcon.Content = UbuntuIconFactory.Create(UbuntuIconKind.Bell, 13, accent);
        ToggleRemindersButton.Content = UbuntuIconFactory.Create(
            _settings.IsRemindersCollapsed ? UbuntuIconKind.ChevronDown : UbuntuIconKind.ChevronUp, 13, secondary);

        // Circular Medallion icons
        CircleLookupBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Search, 13, secondary);
        CircleRemBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Bell, 13, accent);
        CircleLockBtn.Content = UbuntuIconFactory.Create(
            _settings.IsPositionLocked ? UbuntuIconKind.LockClosed : UbuntuIconKind.LockOpen,
            13, _settings.IsPositionLocked ? accent : secondary);
        CircleSettingsBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Settings, 13, secondary);
        CircleHideBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Minimize, 13, secondary);
        CirclePrevDayBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronLeft, 14, secondary);
        CircleNextDayBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronRight, 14, secondary);

        CircleRemBackBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronLeft, 13, secondary);
        CircleRemCloseBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Close, 12, secondary);
        CircleRemPrevDayBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronLeft, 12, secondary);
        CircleRemNextDayBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronRight, 12, secondary);
        CircleDateCalIcon.Content = UbuntuIconFactory.Create(UbuntuIconKind.Calendar, 11, accent);
        CircleMiniPrevBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronLeft, 11, secondary);
        CircleMiniNextBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronRight, 11, secondary);

        // Cultural shapes (TearOffBloc, VerticalScroll, MoonPhase) icons — synced to active theme palette
        var lockKind = _settings.IsPositionLocked ? UbuntuIconKind.LockClosed : UbuntuIconKind.LockOpen;
        var lockTint = _settings.IsPositionLocked ? accent : secondary;

        BlocLookupBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Search, 12, secondary);
        BlocLockBtn.Content = UbuntuIconFactory.Create(lockKind, 12, lockTint);
        BlocSettingsBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Settings, 12, secondary);
        BlocHideBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Minimize, 12, secondary);
        BlocPrevDayBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronLeft, 14, secondary);
        BlocNextDayBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronRight, 14, secondary);
        BlocBellIcon.Content = UbuntuIconFactory.Create(UbuntuIconKind.Bell, 11, accent);

        ScrollLookupBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Search, 12, secondary);
        ScrollLockBtn.Content = UbuntuIconFactory.Create(lockKind, 12, lockTint);
        ScrollSettingsBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Settings, 12, secondary);
        ScrollHideBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Minimize, 12, secondary);
        ScrollPrevDayBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronLeft, 12, secondary);
        ScrollNextDayBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronRight, 12, secondary);
        ScrollBellIcon.Content = UbuntuIconFactory.Create(UbuntuIconKind.Bell, 11, accent);

        MoonLookupBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Search, 12.5, secondary);
        MoonLockBtn.Content = UbuntuIconFactory.Create(lockKind, 12.5, lockTint);
        MoonSettingsBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Settings, 12.5, secondary);
        MoonHideBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Minimize, 12.5, secondary);
        MoonPrevDayBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronLeft, 14, secondary);
        MoonNextDayBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.ChevronRight, 14, secondary);
        MoonBellIcon.Content = UbuntuIconFactory.Create(UbuntuIconKind.Bell, 11, accent);
        CulturalRemCloseBtn.Content = UbuntuIconFactory.Create(UbuntuIconKind.Close, 11, secondary);
    }

    private void ApplyShapeGeometryAndFrame()
    {
        bool isCircular = _settings.ShapeStyle == WidgetShapeStyle.CircularMedallion;
        bool isOctagon = _settings.ShapeStyle == WidgetShapeStyle.OctagonChamfer;
        bool isClassic = UbuntuFrameFactory.IsClassicOrnate(_settings.FrameStyle);

        var metallic = GetWidgetBrush("FrameMetallicBrush");
        var subtle = GetWidgetBrush("FrameSubtleBrush");
        var stdBorder = GetWidgetBrush("WidgetBorderBrush");

        Border[] subCards = [HeroSectionCard, VanNienInfoStrip, ClockWeatherCard, MonthlyCalendarCard, RemindersSection, BlocLunarCard, BlocWeekStripCard, ScrollClockCard, MoonSplitCard, CulturalReminderDrawer];

        if (isCircular)
        {
            MainCard.CornerRadius = new CornerRadius(180);
            MainCardBgLayer.CornerRadius = new CornerRadius(180);
            WallpaperLayer.CornerRadius = new CornerRadius(180);
            WallpaperScrimLayer.CornerRadius = new CornerRadius(180);
            MainCardBgLayer.BorderThickness = new Thickness(0);
            MainCard.Clip = new EllipseGeometry(new Rect(0, 0, 360, 360));
            ClassicFrameHost.Content = UbuntuFrameFactory.CreateCircularOrnamentsOverlay(
                _settings.FrameStyle, 360, metallic, subtle, stdBorder);
            ClassicFrameHost.IsVisible = ClassicFrameHost.Content is not null;
            return;
        }

        if (isOctagon)
        {
            double w = MainCard.Bounds.Width > 50 ? MainCard.Bounds.Width : 376;
            double h = MainCard.Bounds.Height > 50 ? MainCard.Bounds.Height : 420;
            const double chamfer = 22.0;

            MainCard.CornerRadius = new CornerRadius(0);
            MainCardBgLayer.CornerRadius = new CornerRadius(0);
            WallpaperLayer.CornerRadius = new CornerRadius(0);
            WallpaperScrimLayer.CornerRadius = new CornerRadius(0);
            MainCardBgLayer.BorderThickness = new Thickness(0);
            MainCard.Clip = UbuntuFrameFactory.BuildOctagonGeometry(0, 0, w, h, chamfer);
            ContentRootPanel.Margin = new Thickness(8, 9, 8, 9);

            ClassicFrameHost.Content = UbuntuFrameFactory.CreateOctagonOrnamentsOverlay(
                _settings.FrameStyle, w, h, chamfer, metallic, subtle, stdBorder);
            ClassicFrameHost.IsVisible = ClassicFrameHost.Content is not null;
            StyleSubCards(subCards, isClassic, 10);
            return;
        }

        // Standard Vertical, Horizontal Wide, or Cultural shapes
        MainCard.Clip = null;
        ContentRootPanel.Margin = isClassic ? new Thickness(6, 7, 6, 7) : new Thickness(0);
        CulturalShapesHost.Margin = isClassic ? new Thickness(6, 7, 6, 7) : new Thickness(0);

        bool isBorderless = _settings.FrameStyle == WidgetFrameStyle.Borderless;
        Border[] proverbCards = [MainProverbCard, BlocProverbCard, MoonProverbCard];
        foreach (var pCard in proverbCards)
        {
            pCard.BorderThickness = new Thickness(isBorderless ? 0 : 0.9);
            pCard.BorderBrush = isBorderless ? Brushes.Transparent : subtle;
        }

        double outerRadius = _settings.FrameStyle switch
        {
            WidgetFrameStyle.Borderless => 18,
            WidgetFrameStyle.GoldGlow => 20,
            WidgetFrameStyle.SharpMinimal => 6,
            WidgetFrameStyle.ClassicLongevity => 9,
            WidgetFrameStyle.ClassicLotus => 18,
            WidgetFrameStyle.ClassicDongSon => 10,
            WidgetFrameStyle.ClassicBamboo => 11,
            WidgetFrameStyle.ClassicImperial => 5,
            WidgetFrameStyle.ClassicCloud => 15,
            WidgetFrameStyle.ClassicCoin => 10,
            WidgetFrameStyle.ClassicApricot => 16,
            WidgetFrameStyle.ClassicScroll => 12,
            WidgetFrameStyle.ClassicLacquered => 8,
            WidgetFrameStyle.ClassicDouble => 12,
            _ => 22
        };

        double subRadius = isClassic ? Math.Min(11, outerRadius - 2) : (_settings.FrameStyle == WidgetFrameStyle.SharpMinimal ? 5 : 14);
        MainCard.CornerRadius = new CornerRadius(outerRadius);
        MainCardBgLayer.CornerRadius = new CornerRadius(outerRadius);
        WallpaperLayer.CornerRadius = new CornerRadius(Math.Max(0, outerRadius - 1));
        WallpaperScrimLayer.CornerRadius = new CornerRadius(Math.Max(0, outerRadius - 1));

        if (isClassic)
        {
            MainCardBgLayer.BorderThickness = new Thickness(1.8);
            MainCardBgLayer.BorderBrush = metallic;
            ClassicFrameHost.Content = UbuntuFrameFactory.CreateOverlay(_settings.FrameStyle, outerRadius, metallic);
            ClassicFrameHost.IsVisible = true;
        }
        else
        {
            ClassicFrameHost.IsVisible = false;
            ClassicFrameHost.Content = null;

            if (_settings.FrameStyle == WidgetFrameStyle.Borderless)
                MainCardBgLayer.BorderThickness = new Thickness(0);
            else if (_settings.FrameStyle == WidgetFrameStyle.GoldGlow)
            {
                MainCardBgLayer.BorderThickness = new Thickness(2);
                MainCardBgLayer.BorderBrush = metallic;
            }
            else
            {
                MainCardBgLayer.BorderThickness = new Thickness(_settings.FrameStyle == WidgetFrameStyle.SharpMinimal ? 1.4 : 1);
                MainCardBgLayer.BorderBrush = stdBorder;
            }
        }

        StyleSubCards(subCards, isClassic, subRadius);
    }

    private void StyleSubCards(Border[] subCards, bool isClassic, double subRadius)
    {
        if (!isClassic && _settings.FrameStyle == WidgetFrameStyle.Borderless)
        {
            foreach (var c in subCards)
            {
                c.Background = Brushes.Transparent;
                c.BorderThickness = new Thickness(0);
            }
            return;
        }

        IBrush borderBrush = _settings.FrameStyle == WidgetFrameStyle.GoldGlow
            ? GetWidgetBrush("FrameSubtleBrush")
            : GetWidgetBrush("SubCardBorderBrush");

        foreach (var c in subCards)
        {
            c.CornerRadius = new CornerRadius(subRadius);
            c.BorderThickness = new Thickness(1);
            c.Background = GetWidgetBrush("SubCardBgBrush");
            c.BorderBrush = borderBrush;
        }
    }

    private void ApplyFontStyle()
    {
        FontFamily ff = _settings.FontStyle switch
        {
            WidgetFontStyle.ClassicSerif => new FontFamily("Georgia, Liberation Serif, DejaVu Serif, serif"),
            _ => FontFamily.Default
        };
        FontWeight numWeight = _settings.FontStyle == WidgetFontStyle.SleekLight ? FontWeight.Light : FontWeight.Bold;

        // Synchronize font family across entire window for visual consistency
        FontFamily = ff;
        HeroSolarDayText.FontWeight = numWeight;
        HeroLunarDayText.FontWeight = numWeight;
        LiveClockTimeText.FontWeight = numWeight;
        CircleSolarDayText.FontWeight = numWeight;
        CircleLunarDayText.FontWeight = numWeight;
        CircleClockText.FontWeight = numWeight;
        BlocSolarDayText.FontWeight = numWeight;
        BlocLunarDayText.FontWeight = numWeight;
        BlocClockText.FontWeight = numWeight;
        ScrollSolarDayText.FontWeight = numWeight;
        ScrollLunarDayText.FontWeight = numWeight;
        ScrollClockText.FontWeight = numWeight;
        MoonSolarDayText.FontWeight = numWeight;
        MoonLunarDayText.FontWeight = numWeight;
        MoonClockText.FontWeight = numWeight;
    }

    private void ApplyDisplayModeLayout()
    {
        bool isCircular = _settings.ShapeStyle == WidgetShapeStyle.CircularMedallion;
        bool isCultural = IsCulturalShape(_settings.ShapeStyle);
        bool isWide = _settings.ShapeStyle == WidgetShapeStyle.HorizontalWide;

        bool isFull = _settings.DisplayMode == WidgetDisplayMode.FullCalendar;
        bool isAuspicious = _settings.DisplayMode == WidgetDisplayMode.AuspiciousInfo;
        bool showWeather = (isCircular || isCultural)
            ? _settings.DisplayMode != WidgetDisplayMode.ClockAndReminders
            : ModeUsesWeather(_settings.DisplayMode);
        bool showClock = _settings.DisplayMode is WidgetDisplayMode.ClockAndReminders or WidgetDisplayMode.ClockRemindersAndWeather or WidgetDisplayMode.FullCalendar;
        bool showVanNien = isFull || isAuspicious;
        bool showMonth = !isCircular && !isCultural && _settings.IsBlocMonthExpanded;

        ContentRootPanel.IsVisible = !isCircular && !isCultural;
        CircularMedallionView.IsVisible = isCircular;
        CulturalShapesHost.IsVisible = isCultural;
        TearOffBlocView.IsVisible = _settings.ShapeStyle == WidgetShapeStyle.TearOffBloc;
        VerticalScrollView.IsVisible = _settings.ShapeStyle == WidgetShapeStyle.VerticalScroll;
        ScrollBottomRoller.IsVisible = _settings.ShapeStyle == WidgetShapeStyle.VerticalScroll;
        MoonPhaseView.IsVisible = _settings.ShapeStyle == WidgetShapeStyle.MoonPhase;

        if (!isCircular && CircleReminderOverlay.IsVisible)
        {
            CircleReminderOverlay.IsVisible = false;
            CircleMiniCalendarPanel.IsVisible = false;
            CircleMainContent.IsVisible = true;
        }
        if (!isCultural) CulturalReminderDrawer.IsVisible = false;

        if (isCircular)
        {
            MainCard.Width = 360;
            MainCard.Height = 360;
            CircleWeatherDivider.IsVisible = showWeather;
            CircleWeatherCapsule.IsVisible = showWeather;
            CircleTodayBtn.IsVisible = !showWeather;
            CalendarDaysGrid.Children.Clear();
        }
        else if (isCultural)
        {
            MainCard.Width = _settings.ShapeStyle switch
            {
                WidgetShapeStyle.TearOffBloc => 344,
                WidgetShapeStyle.VerticalScroll => 216,
                _ => 362
            };
            MainCard.Height = double.NaN;
            BlocWeatherPanel.IsVisible = showWeather;
            ScrollWeatherPanel.IsVisible = showWeather;
            MoonWeatherPanel.IsVisible = showWeather;
            BlocProverbCard.IsVisible = _settings.ShowDailyProverb;
            MoonProverbCard.IsVisible = _settings.ShowDailyProverb;
            CalendarDaysGrid.Children.Clear();
        }
        else if (isWide)
        {
            MainCard.Width = 548;
            MainCard.Height = double.NaN;

            MainBodyGrid.ColumnDefinitions[0].Width = new GridLength(228, GridUnitType.Pixel);
            MainBodyGrid.ColumnDefinitions[1].Width = new GridLength(1, GridUnitType.Star);

            // Balanced side-by-side top row (Hero on Left, ClockWeather or VanNien on Right, equal height)
            Grid.SetRow(HeroSectionCard, 0);
            Grid.SetColumn(HeroSectionCard, 0);
            Grid.SetColumnSpan(HeroSectionCard, 1);
            HeroSectionCard.Margin = new Thickness(10, 2, 4, 7);
            HeroSectionCard.VerticalAlignment = VerticalAlignment.Stretch;

            if (isAuspicious)
            {
                Grid.SetRow(VanNienInfoStrip, 0);
                Grid.SetColumn(VanNienInfoStrip, 1);
                Grid.SetColumnSpan(VanNienInfoStrip, 1);
                VanNienInfoStrip.Margin = new Thickness(4, 2, 10, 7);
                VanNienInfoStrip.VerticalAlignment = VerticalAlignment.Stretch;

                ClockWeatherCard.IsVisible = false;
            }
            else
            {
                Grid.SetRow(ClockWeatherCard, 0);
                Grid.SetColumn(ClockWeatherCard, 1);
                Grid.SetColumnSpan(ClockWeatherCard, 1);
                ClockWeatherCard.Margin = new Thickness(4, 2, 10, 7);
                ClockWeatherCard.VerticalAlignment = VerticalAlignment.Stretch;

                Grid.SetRow(VanNienInfoStrip, 4);
                Grid.SetColumn(VanNienInfoStrip, 0);
                Grid.SetColumnSpan(VanNienInfoStrip, 2);
                VanNienInfoStrip.Margin = new Thickness(10, 0, 10, 7);
                VanNienInfoStrip.VerticalAlignment = VerticalAlignment.Top;
            }

            // HorizontalWide: Daily Proverb spans full width right ABOVE Reminders (Row 6 above Row 7)
            Grid.SetRow(MainProverbCard, 6);
            Grid.SetColumn(MainProverbCard, 0);
            Grid.SetColumnSpan(MainProverbCard, 2);
            MainProverbCard.IsVisible = _settings.ShowDailyProverb;

            VanNienInfoStrip.IsVisible = showVanNien;
            ClockWeatherCard.IsVisible = showClock;
            ClockWeatherDivider.IsVisible = showWeather;
            WeatherSection.IsVisible = showWeather;
            MonthlyCalendarCard.IsVisible = showMonth;
        }
        else
        {
            // Vertical & Octagon single-column layout
            MainCard.Width = 376;
            MainCard.Height = double.NaN;

            MainBodyGrid.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
            MainBodyGrid.ColumnDefinitions[1].Width = new GridLength(0, GridUnitType.Pixel);

            Grid.SetRow(HeroSectionCard, 0);
            Grid.SetColumn(HeroSectionCard, 0);
            Grid.SetColumnSpan(HeroSectionCard, 1);
            HeroSectionCard.Margin = new Thickness(10, 2, 10, 7);
            HeroSectionCard.VerticalAlignment = VerticalAlignment.Top;

            // Vertical & Octagon: Daily Proverb right ABOVE Clock & Weather (Row 2 above Row 3)
            Grid.SetRow(MainProverbCard, 2);
            Grid.SetColumn(MainProverbCard, 0);
            Grid.SetColumnSpan(MainProverbCard, 2);
            MainProverbCard.IsVisible = _settings.ShowDailyProverb;

            Grid.SetRow(ClockWeatherCard, 3);
            Grid.SetColumn(ClockWeatherCard, 0);
            Grid.SetColumnSpan(ClockWeatherCard, 1);
            ClockWeatherCard.Margin = new Thickness(10, 0, 10, 7);
            ClockWeatherCard.VerticalAlignment = VerticalAlignment.Top;

            Grid.SetRow(VanNienInfoStrip, 4);
            Grid.SetColumn(VanNienInfoStrip, 0);
            Grid.SetColumnSpan(VanNienInfoStrip, 1);
            VanNienInfoStrip.Margin = new Thickness(10, 0, 10, 7);
            VanNienInfoStrip.VerticalAlignment = VerticalAlignment.Top;

            WideFestiveBanner.IsVisible = false;
            VanNienInfoStrip.IsVisible = showVanNien;
            ClockWeatherCard.IsVisible = showClock;
            ClockWeatherDivider.IsVisible = showWeather;
            WeatherSection.IsVisible = showWeather;
            MonthlyCalendarCard.IsVisible = showMonth;
        }

        if (!isCircular && !isCultural)
        {
            ToggleMonthCardButton.Content = UbuntuIconFactory.Create(
                showMonth ? UbuntuIconKind.ChevronUp : UbuntuIconKind.ChevronDown,
                14, GetWidgetBrush("TextSecondaryBrush"));

            if (showMonth && CalendarDaysGrid.Children.Count == 0) BuildCalendarMonth();
            else if (!showMonth) CalendarDaysGrid.Children.Clear();
        }

        if (showWeather)
        {
            if (!_weatherTimer.IsEnabled) _weatherTimer.Start();
            if (_lastWeather is null) _ = RefreshWeatherAsync(forceResolveLocation: false);
        }
        else
        {
            _weatherTimer.Stop();
        }
    }

    private void ApplyRemindersCollapsedVisual()
    {
        bool collapsed = _settings.IsRemindersCollapsed;
        RemindersBodyPanel.IsVisible = !collapsed;
        RemindersHeaderGrid.Margin = collapsed ? new Thickness(0) : new Thickness(0, 0, 0, 6);
        ToggleRemindersButton.Content = UbuntuIconFactory.Create(
            collapsed ? UbuntuIconKind.ChevronDown : UbuntuIconKind.ChevronUp,
            13, GetWidgetBrush("TextSecondaryBrush"));
    }

    // =========================================================================
    // MINUTE-ALIGNED CLOCK, REMINDER TRIGGERING & SNOOZE
    // =========================================================================

    private void TickTimer_Tick(object? sender, EventArgs e)
    {
        ScheduleNextMinuteTick();

        if (DateTime.Today != _currentToday)
        {
            if (_settings.AutoCheckUpdates && (DateTime.UtcNow - _lastAutoUpdateCheckUtc).TotalHours >= 20)
            {
                _ = CheckForUpdatesAsync(manualTrigger: false);
            }
            bool wasOnOld = _selectedDate.Date == _currentToday.Date;
            _currentToday = DateTime.Today;
            _cachedTodayLunar = LunarCalendarEngine.GetLunarDate(_currentToday);
            if (wasOnOld)
            {
                _selectedDate = _currentToday;
                _displayedMonth = new DateTime(_currentToday.Year, _currentToday.Month, 1);
                _circleMiniMonth = _displayedMonth;
            }
            BuildCalendarMonth();
            UpdateSelectedDayDetails(_selectedDate);
            UpdateTrayTooltip();
            if (_settings.BackgroundMode == WidgetBackgroundMode.Random)
            {
                _activeBackgroundIndex = UbuntuBackgroundService.PickRandomIndex(_activeBackgroundIndex);
                ApplyBackgroundVisual();
            }
        }

        UpdateLiveClock();
        CheckDueReminders();
        CheckAutoCelebrationSchedule();
    }

    private void UpdateLiveClock()
    {
        DateTime now = DateTime.Now;
        string hhmm = now.ToString("HH:mm");
        LiveClockTimeText.Text = hhmm;
        CircleClockText.Text = hhmm;
        BlocClockText.Text = hhmm;
        ScrollClockText.Text = hhmm;
        MoonClockText.Text = hhmm;

        LiveClockDateLineText.Text = $"{LunarCalendarEngine.GetVietnameseDayOfWeek(now.DayOfWeek)}, {now:dd/MM/yyyy}";
        var (hourCanChi, isHoangDao) = LunarCalendarEngine.GetCurrentHourInfo(now);
        LiveClockSubLineText.Text = isHoangDao ? $"Giờ {hourCanChi} · Giờ Hoàng đạo" : $"Giờ {hourCanChi}";
        ScrollHourCanChiText.Text = $"Giờ {hourCanChi}";

        UpdateCircularClockHands(now);
        UpdateCircleBottomSummary(hourCanChi);
    }

    private void UpdateCircleBottomSummary(string? hourCanChi = null)
    {
        if (string.IsNullOrEmpty(hourCanChi))
        {
            hourCanChi = LunarCalendarEngine.GetCurrentHourInfo(DateTime.Now).CanChi;
        }
        var lunar = LunarCalendarEngine.GetLunarDate(_selectedDate);
        int count = _reminderService.GetRemindersForDate(_selectedDate, lunar).Count;
        CircleBottomSummaryText.Text = count > 0
            ? $"Giờ {hourCanChi} · {count} nhắc việc"
            : $"Giờ {hourCanChi} · + Nhắc việc";
    }

    private void CheckDueReminders()
    {
        if (_settings.DoNotDisturbMode) return;

        DateTime now = DateTime.Now;
        var due = _reminderService.GetDueNotifications(now, _cachedTodayLunar);
        if (due.Count == 0) return;

        foreach (var item in due) _reminderService.MarkNotifiedToday(item.Id, now.Date);
        ShowReminderAlertWindow(due, now.Date, _cachedTodayLunar, _settings.ReminderAlertPosition, isPreview: false);
    }

    public void ShowPreviewReminderAlert(ReminderAlertPosition pos)
    {
        var today = DateTime.Today;
        var sample = new ReminderItem
        {
            Title = "Nhắc việc mẫu — Bấm \"Bỏ qua\" hoặc \"Hoãn 5p\"",
            CalendarType = ReminderCalendarType.Lunar,
            RemindTime = DateTime.Now.ToString("HH:mm")
        };
        ShowReminderAlertWindow([sample], today, _cachedTodayLunar, pos, isPreview: true);
    }

    private void ShowReminderAlertWindow(
        IReadOnlyList<ReminderItem> list,
        DateTime solar,
        LunarDate lunar,
        ReminderAlertPosition pos,
        bool isPreview)
    {
        Action? onComplete = null;
        if (!isPreview && list.Count == 1 && list[0].Recurrence == ReminderRecurrence.None)
        {
            string id = list[0].Id;
            onComplete = () =>
            {
                _reminderService.SetCompleted(id, true);
                RefreshSelectedDayReminders();
            };
        }

        Action<int>? onSnooze = isPreview
            ? null
            : minutes =>
            {
                var snoozedItems = list.ToList();
                DispatcherTimer.RunOnce(() =>
                {
                    if (_isExiting || _settings.DoNotDisturbMode) return;
                    DateTime now = DateTime.Now;
                    var todayLunar = LunarCalendarEngine.GetLunarDate(now.Date);
                    ShowReminderAlertWindow(snoozedItems, now.Date, todayLunar, _settings.ReminderAlertPosition, isPreview: false);
                }, TimeSpan.FromMinutes(minutes));
            };

        var alert = new ReminderAlertWindow(list, solar, lunar, pos, onComplete, onSnooze);
        _activeAlerts.Add(alert);
        alert.Closed += (_, _) => _activeAlerts.Remove(alert);
        alert.Show();
        alert.Activate();
    }

    // =========================================================================
    // MONTHLY CALENDAR GRID & MINI CALENDAR INSIDE CIRCLE
    // =========================================================================

    private void EnsureMonthCombos()
    {
        if (_monthCombosInitialized) return;
        _monthCombosInitialized = true;
        for (int m = 1; m <= 12; m++) MonthSelectCombo.Items.Add($"Thg {m}");
        for (int y = 1950; y <= 2099; y++) YearSelectCombo.Items.Add(y);
    }

    private void BuildCalendarMonth()
    {
        if (!_settings.IsBlocMonthExpanded || _settings.ShapeStyle == WidgetShapeStyle.CircularMedallion)
        {
            CalendarDaysGrid.Children.Clear();
            return;
        }

        EnsureMonthCombos();
        CalendarDaysGrid.Children.Clear();

        DateTime first = new(_displayedMonth.Year, _displayedMonth.Month, 1);
        int offset = ((int)first.DayOfWeek + 6) % 7;
        DateTime start = first.AddDays(-offset);

        for (int i = 0; i < 42; i++)
        {
            DateTime dt = start.AddDays(i);
            LunarDate lunar = LunarCalendarEngine.GetLunarDate(dt);
            var dayRems = _reminderService.GetRemindersForDate(dt, lunar);
            var item = new CalendarDayItem
            {
                SolarDate = dt,
                Lunar = lunar,
                IsCurrentMonth = dt.Month == _displayedMonth.Month && dt.Year == _displayedMonth.Year,
                IsToday = dt.Date == _currentToday.Date,
                IsSelected = dt.Date == _selectedDate.Date,
                ReminderCount = dayRems.Count,
                ReminderTitles = dayRems.Select(r => r.Title).ToList()
            };
            CalendarDaysGrid.Children.Add(BuildDayCellButton(item));
        }

        CalendarMonthTitle.Text = $"THÁNG {_displayedMonth.Month} - {_displayedMonth.Year}";
        MonthSelectCombo.SelectedIndex = _displayedMonth.Month - 1;
        YearSelectCombo.SelectedItem = _displayedMonth.Year;
    }

    private Button BuildDayCellButton(CalendarDayItem item)
    {
        var grid = new Grid
        {
            Margin = new Thickness(2, 1.5, 2, 1.5),
            Opacity = item.IsCurrentMonth ? 1.0 : 0.36,
            RowDefinitions = new RowDefinitions("Auto,Auto,*")
        };

        var topRow = new Grid();
        var solarStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, HorizontalAlignment = HorizontalAlignment.Left };
        solarStack.Children.Add(new TextBlock
        {
            Text = item.SolarDayText,
            FontSize = 12.5,
            FontWeight = FontWeight.Bold,
            Foreground = item.IsRedSolarDay ? GetWidgetBrush("SundayBrush") : GetWidgetBrush("TextPrimaryBrush")
        });
        if (item.IsHoangDao || item.IsHacDao)
        {
            solarStack.Children.Add(new Ellipse
            {
                Width = 4.5,
                Height = 4.5,
                Fill = GetWidgetBrush(item.IsHoangDao ? "HoangDaoBrush" : "HacDaoBrush"),
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 2, 0, 0)
            });
        }
        topRow.Children.Add(solarStack);

        if (item.HasReminders)
        {
            topRow.Children.Add(new Border
            {
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Background = GetWidgetBrush("ReminderBrush"),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(3, 0),
                Child = new TextBlock { Text = item.ReminderCount.ToString(), FontSize = 8, FontWeight = FontWeight.Bold, Foreground = Brushes.White }
            });
        }
        Grid.SetRow(topRow, 0);
        grid.Children.Add(topRow);

        var lunarText = new TextBlock
        {
            Text = item.LunarDayText,
            FontSize = 9,
            FontWeight = item.IsLunarSpecial ? FontWeight.Bold : FontWeight.SemiBold,
            Foreground = item.IsLunarSpecial ? GetWidgetBrush("AccentGoldBrush") : GetWidgetBrush("TextSecondaryBrush"),
            HorizontalAlignment = HorizontalAlignment.Right
        };
        Grid.SetRow(lunarText, 1);
        grid.Children.Add(lunarText);

        var subText = new TextBlock
        {
            Text = item.CellSubtitleText,
            FontSize = 7.6,
            FontWeight = item.IsSubtitleRed ? FontWeight.SemiBold : FontWeight.Normal,
            Foreground = item.IsSubtitleRed ? GetWidgetBrush("SundayBrush") : GetWidgetBrush("TextMutedBrush"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        Grid.SetRow(subText, 2);
        grid.Children.Add(subText);

        IBrush bg = Brushes.Transparent;
        IBrush border = Brushes.Transparent;
        if (item.IsTraditionalTet) { bg = new SolidColorBrush(Color.Parse("#24F59E0B")); border = new SolidColorBrush(Color.Parse("#70F59E0B")); }
        if (item.IsTetNguyenDan) { bg = new SolidColorBrush(Color.Parse("#3CD92626")); border = new SolidColorBrush(Color.Parse("#CCFBBF24")); }
        if (item.IsSelected) { bg = GetWidgetBrush("CellSelectedBrush"); border = GetWidgetBrush("AccentGoldBrush"); }
        if (item.IsToday) { bg = GetWidgetBrush("TodayCellBgBrush"); border = GetWidgetBrush("AccentGoldBrush"); }

        var frame = new Border
        {
            CornerRadius = new CornerRadius(6),
            Margin = new Thickness(1),
            Background = bg,
            BorderBrush = border,
            BorderThickness = new Thickness(1.2),
            Child = grid
        };

        var btn = new Button
        {
            Height = 48,
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            Background = Brushes.Transparent,
            BorderBrush = GetWidgetBrush("GridLineBrush"),
            BorderThickness = new Thickness(0, 0, 1, 1),
            CornerRadius = new CornerRadius(0),
            Content = frame
        };
        ToolTip.SetTip(btn, item.TooltipText);
        btn.Click += (_, _) =>
        {
            bool changedMonth = item.SolarDate.Month != _displayedMonth.Month || item.SolarDate.Year != _displayedMonth.Year;
            _selectedDate = item.SolarDate.Date;
            if (changedMonth) _displayedMonth = new DateTime(item.SolarDate.Year, item.SolarDate.Month, 1);
            BuildCalendarMonth();
            UpdateSelectedDayDetails(_selectedDate);
        };
        return btn;
    }

    private void BuildCircleMiniCalendar()
    {
        CircleMiniDaysGrid.Children.Clear();
        CircleMiniMonthTitle.Text = $"Thg {_circleMiniMonth.Month}/{_circleMiniMonth.Year}";

        DateTime first = new(_circleMiniMonth.Year, _circleMiniMonth.Month, 1);
        int offset = ((int)first.DayOfWeek + 6) % 7;
        DateTime start = first.AddDays(-offset);

        for (int i = 0; i < 42; i++)
        {
            DateTime dt = start.AddDays(i);
            bool inMonth = dt.Month == _circleMiniMonth.Month && dt.Year == _circleMiniMonth.Year;
            bool isSel = dt.Date == _selectedDate.Date;
            bool isToday = dt.Date == _currentToday.Date;

            var btn = new Button
            {
                Content = dt.Day.ToString(),
                FontSize = 9,
                FontWeight = isSel || isToday ? FontWeight.Bold : FontWeight.Normal,
                Height = 20,
                Padding = new Thickness(0),
                Margin = new Thickness(0.5),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                CornerRadius = new CornerRadius(5),
                Opacity = inMonth ? 1.0 : 0.35,
                Background = isSel ? GetWidgetBrush("TodayBgBrush") : (isToday ? GetWidgetBrush("AccentSoftBrush") : Brushes.Transparent),
                Foreground = isSel ? GetWidgetBrush("TodayTextBrush") : (dt.DayOfWeek == DayOfWeek.Sunday ? GetWidgetBrush("SundayBrush") : GetWidgetBrush("TextPrimaryBrush")),
                BorderThickness = new Thickness(isToday && !isSel ? 1 : 0),
                BorderBrush = GetWidgetBrush("AccentGoldBrush")
            };
            btn.Click += (_, _) =>
            {
                _selectedDate = dt.Date;
                _displayedMonth = new DateTime(dt.Year, dt.Month, 1);
                CircleMiniCalendarPanel.IsVisible = false;
                UpdateSelectedDayDetails(_selectedDate);
            };
            CircleMiniDaysGrid.Children.Add(btn);
        }
    }

    // =========================================================================
    // SELECTED DAY DETAILS, FESTIVE VISUALS & REMINDERS
    // =========================================================================

    private void UpdateSelectedDayDetails(DateTime solarDate)
    {
        _selectedDate = solarDate.Date;
        LunarDate lunar = LunarCalendarEngine.GetLunarDate(_selectedDate);
        string weekday = LunarCalendarEngine.GetVietnameseDayOfWeek(_selectedDate.DayOfWeek);

        // Standard view
        HeroSolarDayText.Text = _selectedDate.Day.ToString();
        HeroSolarMonthYearText.Text = $"Tháng {_selectedDate.Month} năm {_selectedDate.Year}";
        if (!string.IsNullOrEmpty(lunar.HolidayName))
        {
            HeroSolarSubText.Text = lunar.HolidayName;
            HeroSolarSubText.Foreground = GetWidgetBrush("SundayBrush");
        }
        else
        {
            HeroSolarSubText.Text = weekday;
            HeroSolarSubText.Foreground = _selectedDate.DayOfWeek == DayOfWeek.Sunday
                ? GetWidgetBrush("SundayBrush")
                : GetWidgetBrush("TextSecondaryBrush");
        }

        var festival = HolidayService.GetFestivalInfo(_selectedDate, lunar);
        HeroLunarDayText.Text = lunar.Day.ToString();
        HeroLunarMonthYearText.Text = festival?.ShortLunarLabel ?? $"Tháng {lunar.MonthName} năm {lunar.YearCanChi}";
        HeroLunarCanChiText.Text = $"Ngày {lunar.DayCanChi} - Tháng {lunar.MonthCanChi}";

        // Circular view sync
        CircleSolarDayText.Text = _selectedDate.Day.ToString();
        CircleSolarMonthText.Text = $"Thg {_selectedDate.Month} · {_selectedDate.Year}";
        CircleSolarSubText.Text = !string.IsNullOrEmpty(lunar.HolidayName) ? lunar.HolidayName : weekday;
        CircleSolarSubText.Foreground = !string.IsNullOrEmpty(lunar.HolidayName) || _selectedDate.DayOfWeek == DayOfWeek.Sunday
            ? GetWidgetBrush("SundayBrush")
            : GetWidgetBrush("TextSecondaryBrush");
        CircleLunarDayText.Text = lunar.Day.ToString();
        CircleLunarMonthText.Text = $"Thg {lunar.MonthName} {lunar.YearCanChi}";
        CircleLunarCanChiText.Text = $"Ngày {lunar.DayCanChi}";
        CircleRemDateLabel.Text = $"{_selectedDate:dd/MM/yyyy}";

        string qText = lunar.Quality switch
        {
            DayQuality.HoangDao => "Hoàng đạo",
            DayQuality.HacDao => "Hắc đạo",
            _ => "Bình thường"
        };
        CircleStatusText.Text = festival is not null
            ? festival.BadgeTitle
            : (!string.IsNullOrEmpty(lunar.SolarTerm) ? $"{lunar.SolarTerm} · {qText}" : $"Ngày {qText}");

        ApplyFestiveVisual(festival);

        if (lunar.Quality == DayQuality.HoangDao || lunar.Quality == DayQuality.HacDao)
        {
            var brush = GetWidgetBrush(lunar.Quality == DayQuality.HoangDao ? "HoangDaoBrush" : "HacDaoBrush");
            LunarQualityPillText.Text = lunar.Quality == DayQuality.HoangDao ? "Hoàng đạo" : "Hắc đạo";
            LunarQualityPillText.Foreground = brush;
            LunarQualityDot.Fill = brush;
            LunarQualityPill.IsVisible = true;
        }
        else
        {
            LunarQualityPill.IsVisible = false;
        }

        string qLower = lunar.Quality switch
        {
            DayQuality.HoangDao => "Ngày hoàng đạo",
            DayQuality.HacDao => "Ngày hắc đạo",
            _ => "Ngày bình thường"
        };
        DayElementText.Text = $"Mệnh ngày: {lunar.DayElement} - {qLower}";
        AuspiciousHoursText.Text = $"Giờ hoàng đạo: {lunar.AuspiciousHours}";
        ClashingAgesText.Text = $"Tuổi xung: {lunar.ClashingAges}";

        RefreshSelectedDayReminders(lunar);
        UpdateReminderPreview();
        if (_settings.ShapeStyle == WidgetShapeStyle.TearOffBloc)
            BuildBlocWeekStrip(_selectedDate);

        UpdateCircleBottomSummary();
        UpdateCulturalShapesDayData(_selectedDate, lunar, weekday, qText);
    }

    private void ApplyFestiveVisual(LunarFestivalInfo? festival)
    {
        bool isWide = _settings.ShapeStyle == WidgetShapeStyle.HorizontalWide;

        if (festival is null)
        {
            if (!_wasFestiveVisualActive) return;
            _wasFestiveVisualActive = false;
            FestiveHeroBg.IsVisible = false;
            FestiveHeroBanner.IsVisible = false;
            WideFestiveBanner.IsVisible = false;
            HeroSolarDayText.Foreground = GetWidgetBrush("BigSolarNumBrush");
            HeroLunarDayText.Foreground = GetWidgetBrush("BigLunarNumBrush");
            CircleSolarDayText.Foreground = GetWidgetBrush("BigSolarNumBrush");
            CircleLunarDayText.Foreground = GetWidgetBrush("BigLunarNumBrush");
            CircleStatusPill.Background = GetWidgetBrush("AccentSoftBrush");
            CircleStatusText.Foreground = GetWidgetBrush("AccentGoldBrush");
            ApplyShapeGeometryAndFrame();
            return;
        }

        _wasFestiveVisualActive = true;

        var palette = UbuntuFestivalVisualFactory.GetPalette(festival.Mood);
        bool isGrand = festival.Tier is LunarFestivalTier.TetNguyenDan or LunarFestivalTier.NationalHoliday;

        FestiveHeroBg.Background = palette.HeroOverlayBrush;
        FestiveHeroBg.IsVisible = true;

        // Detached full-width banner in HorizontalWide mode so the 2 top cards remain balanced!
        if (isWide)
        {
            FestiveHeroBanner.IsVisible = false;
            WideFestiveBanner.Background = palette.BannerBgBrush;
            WideFestiveBanner.BorderBrush = palette.BannerBorderBrush;
            WideFestiveTitleText.Text = festival.BadgeTitle;
            WideFestiveTitleText.Foreground = palette.TitleBrush;
            WideFestiveGreetingText.Text = festival.GreetingLine;
            WideFestiveEmblemLeft.Data = palette.EmblemGeo;
            WideFestiveEmblemRight.Data = palette.EmblemGeo;
            WideFestiveEmblemLeft.Stroke = palette.EmblemBrush;
            WideFestiveEmblemRight.Stroke = palette.EmblemBrush;
            WideFestiveEmblemLeft.Fill = palette.StrokeOnlyEmblem ? Brushes.Transparent : palette.EmblemBrush;
            WideFestiveEmblemRight.Fill = palette.StrokeOnlyEmblem ? Brushes.Transparent : palette.EmblemBrush;
            WideFestiveBanner.IsVisible = true;
        }
        else
        {
            WideFestiveBanner.IsVisible = false;
            FestiveHeroBanner.Background = palette.BannerBgBrush;
            FestiveHeroBanner.BorderBrush = palette.BannerBorderBrush;
            FestiveBannerTitleText.Text = festival.BadgeTitle;
            FestiveBannerTitleText.Foreground = palette.TitleBrush;
            FestiveBannerGreetingText.Text = festival.GreetingLine;
            FestiveEmblemLeft.Data = palette.EmblemGeo;
            FestiveEmblemRight.Data = palette.EmblemGeo;
            FestiveEmblemLeft.Stroke = palette.EmblemBrush;
            FestiveEmblemRight.Stroke = palette.EmblemBrush;
            FestiveEmblemLeft.StrokeThickness = palette.StrokeOnlyEmblem ? 1.15 : 0.4;
            FestiveEmblemRight.StrokeThickness = palette.StrokeOnlyEmblem ? 1.15 : 0.4;
            FestiveEmblemLeft.Fill = palette.StrokeOnlyEmblem ? Brushes.Transparent : palette.EmblemBrush;
            FestiveEmblemRight.Fill = palette.StrokeOnlyEmblem ? Brushes.Transparent : palette.EmblemBrush;
            FestiveHeroBanner.IsVisible = true;
        }

        CircleStatusPill.Background = palette.BannerBgBrush;
        CircleStatusText.Foreground = palette.TitleBrush;

        HeroSectionCard.BorderBrush = palette.BannerBorderBrush;
        HeroSectionCard.BorderThickness = new Thickness(isGrand ? 1.5 : 1.25);

        HeroSolarDayText.Foreground = GetWidgetBrush("BigSolarNumBrush");
        HeroLunarDayText.Foreground = GetWidgetBrush("BigLunarNumBrush");
        CircleSolarDayText.Foreground = GetWidgetBrush("BigSolarNumBrush");
        CircleLunarDayText.Foreground = GetWidgetBrush("BigLunarNumBrush");
        if (isGrand)
        {
            var gold = new SolidColorBrush(Color.Parse("#FFFEF08A"));
            if (festival.IsSolarHighlight) { HeroSolarDayText.Foreground = gold; CircleSolarDayText.Foreground = gold; }
            else { HeroLunarDayText.Foreground = gold; CircleLunarDayText.Foreground = gold; }
        }
    }

    private void RefreshSelectedDayReminders(LunarDate? preLunar = null)
    {
        var lunar = preLunar ?? LunarCalendarEngine.GetLunarDate(_selectedDate);
        var items = _reminderService.GetDisplayReminders(_settings.ReminderViewFilter, _selectedDate, lunar);

        RemindersListPanel.Children.Clear();
        foreach (var entry in items)
            RemindersListPanel.Children.Add(BuildReminderRow(entry, isCompactCircle: false));

        RemindersHeaderText.Text = _settings.ReminderViewFilter switch
        {
            ReminderViewFilter.All => "TẤT CẢ NHẮC VIỆC",
            ReminderViewFilter.ByWeek => FormatWeekHeader(_selectedDate),
            _ => $"NHẮC VIỆC NGÀY {_selectedDate:dd/MM}"
        };

        ReminderCountText.Text = items.Count.ToString();
        ReminderCountBadge.IsVisible = items.Count > 0;
        RemindersScrollViewer.IsVisible = items.Count > 0;
        EmptyRemindersText.IsVisible = items.Count == 0;
        RemindersScrollViewer.MaxHeight = items.Count < 7 ? double.PositiveInfinity : 230;
        RemindersScrollViewer.VerticalScrollBarVisibility = items.Count < 7
            ? Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
            : Avalonia.Controls.Primitives.ScrollBarVisibility.Auto;

        // Also refresh Circular Reminder List (always shows selected day's reminders)
        var dayItems = _reminderService.GetDisplayReminders(ReminderViewFilter.ByDay, _selectedDate, lunar);
        CircleRemindersListPanel.Children.Clear();
        if (dayItems.Count == 0)
        {
            CircleRemindersListPanel.Children.Add(new TextBlock
            {
                Text = "Chưa có nhắc việc — chọn ngày ở trên hoặc nhập mới",
                FontSize = 9.5,
                Foreground = GetWidgetBrush("TextMutedBrush"),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(4, 10)
            });
        }
        else
        {
            foreach (var entry in dayItems)
                CircleRemindersListPanel.Children.Add(BuildReminderRow(entry, isCompactCircle: true));
        }

        // Sync Cultural Reminder Drawer & badges (follows active ReminderViewFilter consistently with Windows!)
        string culturalLabel = items.Count > 0 ? $"{items.Count} nhắc việc" : "+ Nhắc việc";
        BlocReminderBtnText.Text = culturalLabel;
        ScrollReminderBtnText.Text = culturalLabel;
        MoonReminderBtnText.Text = culturalLabel;
        CulturalRemHeaderText.Text = RemindersHeaderText.Text;
        CulturalRemindersListPanel.Children.Clear();
        if (items.Count == 0)
        {
            CulturalRemindersListPanel.Children.Add(new TextBlock
            {
                Text = "Chưa có nhắc việc.",
                FontSize = 9.2,
                Foreground = GetWidgetBrush("TextMutedBrush")
            });
        }
        else
        {
            foreach (var entry in items)
                CulturalRemindersListPanel.Children.Add(BuildReminderRow(entry, isCompactCircle: true));
        }

        if (_settings.ShapeStyle == WidgetShapeStyle.TearOffBloc)
            BuildBlocWeekStrip(_selectedDate);

        UpdateCircleBottomSummary();
    }

    private Border BuildReminderRow(ReminderDisplayItem entry, bool isCompactCircle)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto") };

        var bar = new Border
        {
            Width = 3,
            CornerRadius = new CornerRadius(1.5),
            Margin = new Thickness(0, 1, 6, 1),
            Background = GetWidgetBrush(entry.IsLunar ? "BigLunarNumBrush" : "TodayBgBrush")
        };
        Grid.SetColumn(bar, 0);
        grid.Children.Add(bar);

        var cb = new CheckBox
        {
            IsChecked = entry.IsCompleted,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 5, 0)
        };
        cb.IsCheckedChanged += (_, _) =>
        {
            _reminderService.SetCompleted(entry.Item.Id, cb.IsChecked == true);
            RefreshSelectedDayReminders();
        };
        Grid.SetColumn(cb, 1);
        grid.Children.Add(cb);

        var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 1.5 };
        textStack.Children.Add(new TextBlock
        {
            Text = entry.Title,
            FontSize = isCompactCircle ? 10.4 : 11.2,
            FontWeight = FontWeight.SemiBold,
            Foreground = GetWidgetBrush(entry.IsCompleted ? "TextMutedBrush" : "TextPrimaryBrush"),
            TextDecorations = entry.IsCompleted ? TextDecorations.Strikethrough : null,
            TextWrapping = TextWrapping.Wrap
        });

        var metaRow = new WrapPanel { Orientation = Orientation.Horizontal };
        metaRow.Children.Add(new TextBlock
        {
            Text = entry.HasTimeBadge ? $"{entry.TimeBadge} · {entry.CleanSubtitle}" : entry.CleanSubtitle,
            FontSize = isCompactCircle ? 8.8 : 9.4,
            Foreground = GetWidgetBrush("TextSecondaryBrush"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 5, 0)
        });

        // Relative Countdown Pill ("Hôm nay", "Ngày mai", "Còn X ngày")
        if (entry.HasCountdownBadge && !entry.IsCompleted)
        {
            metaRow.Children.Add(new Border
            {
                Background = GetWidgetBrush("AccentSoftBrush"),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(4.5, 0.5),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = entry.CountdownBadge,
                    FontSize = 8.4,
                    FontWeight = FontWeight.Bold,
                    Foreground = GetWidgetBrush("AccentGoldBrush")
                }
            });
        }
        textStack.Children.Add(metaRow);
        Grid.SetColumn(textStack, 2);
        grid.Children.Add(textStack);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        var secBrush = GetWidgetBrush("TextSecondaryBrush");

        var editBtn = new Button
        {
            Content = UbuntuIconFactory.Create(UbuntuIconKind.Edit, 12, secBrush),
            Classes = { "iconBtn" },
            Width = 22,
            Height = 22
        };
        ToolTip.SetTip(editBtn, "Sửa nhắc việc");
        editBtn.Click += (_, _) => BeginEditReminder(entry.Item, isCompactCircle);
        actions.Children.Add(editBtn);

        if (!isCompactCircle)
        {
            var gcalBtn = new Button
            {
                Content = UbuntuIconFactory.Create(UbuntuIconKind.CalendarPlus, 12.5, secBrush),
                Classes = { "iconBtn" },
                Width = 22,
                Height = 22
            };
            ToolTip.SetTip(gcalBtn, "Lưu lên Google Calendar");
            gcalBtn.Click += (_, _) => CloudSyncHelper.OpenInGoogleCalendar(entry.Item);
            actions.Children.Add(gcalBtn);
        }

        var delBtn = new Button
        {
            Content = UbuntuIconFactory.Create(UbuntuIconKind.Close, 11.5, secBrush),
            Classes = { "iconBtn" },
            Width = 22,
            Height = 22
        };
        ToolTip.SetTip(delBtn, "Xóa nhắc việc");
        delBtn.Click += (_, _) =>
        {
            if (_editingReminderId == entry.Item.Id) CancelEditingState();
            _reminderService.Delete(entry.Item.Id);
            BuildCalendarMonth();
            UpdateSelectedDayDetails(_selectedDate);
        };
        actions.Children.Add(delBtn);

        Grid.SetColumn(actions, 3);
        grid.Children.Add(actions);

        return new Border
        {
            Background = GetWidgetBrush("WidgetCardBrush"),
            BorderBrush = GetWidgetBrush("SubCardBorderBrush"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(6, 4.5, 4, 4.5),
            Child = grid
        };
    }

    private void BeginEditReminder(ReminderItem item, bool inCircle)
    {
        _editingReminderId = item.Id;
        _newReminderCalendarType = item.CalendarType;
        _newReminderRecurrence = item.Recurrence;

        if (inCircle && IsCulturalShape(_settings.ShapeStyle))
        {
            CulturalRemTitleBox.Text = item.Title;
            SetTimePickers(CulturalHourCombo, CulturalMinuteCombo, item.RemindTime);
            CulturalCalTypeBtn.Content = _newReminderCalendarType == ReminderCalendarType.Solar ? "Dương" : "Âm";
            CulturalRecTypeBtn.Content = _newReminderRecurrence switch
            {
                ReminderRecurrence.Monthly => "Tháng",
                ReminderRecurrence.Yearly => "Năm",
                _ => "1 lần"
            };
            CulturalSaveRemBtn.Content = "Sửa";
            CulturalRemErrorText.IsVisible = false;
            Dispatcher.UIThread.Post(() => CulturalRemTitleBox.Focus(), DispatcherPriority.Input);
        }
        else if (inCircle)
        {
            CircleRemTitleBox.Text = item.Title;
            SetTimePickers(CircleHourCombo, CircleMinuteCombo, item.RemindTime);
            UpdateCircleRemToggleLabels();
            CircleSaveRemBtn.Content = "Cập nhật";
            CircleRemErrorText.IsVisible = false;
            Dispatcher.UIThread.Post(() => CircleRemTitleBox.Focus(), DispatcherPriority.Input);
        }
        else
        {
            if (_settings.IsRemindersCollapsed)
            {
                _settings.IsRemindersCollapsed = false;
                ApplyRemindersCollapsedVisual();
            }
            AddReminderForm.IsVisible = true;
            ReminderTitleBox.Text = item.Title;
            SetTimePickers(ReminderHourCombo, ReminderMinuteCombo, item.RemindTime);
            SaveReminderBtn.Content = "Cập nhật";
            ReminderErrorText.IsVisible = false;
            UpdateReminderFormSelectors();
            FocusReminderTitleBox();
        }
    }

    private void CancelEditingState()
    {
        _editingReminderId = null;
        SaveReminderBtn.Content = "Lưu";
        CircleSaveRemBtn.Content = "+ Lưu";
        ResetTimePickersToDefault();
    }

    private static string FormatWeekHeader(DateTime date)
    {
        var (start, end) = ReminderService.GetWeekBounds(date);
        return $"NHẮC VIỆC TUẦN {start:dd/MM} – {end:dd/MM}";
    }

    // =========================================================================
    // WEATHER & 5-DAY FORECAST (OPEN-METEO VIA LINUX CURL/WGET)
    // =========================================================================

    private async Task RefreshWeatherAsync(bool forceResolveLocation)
    {
        _weatherCts?.Cancel();
        _weatherCts?.Dispose();
        _weatherCts = new CancellationTokenSource();
        var ct = _weatherCts.Token;

        try
        {
            double lat, lon;
            string locName;

            if (!forceResolveLocation && _settings.WeatherLatitude.HasValue && _settings.WeatherLongitude.HasValue && !string.IsNullOrWhiteSpace(_settings.WeatherResolvedLocation))
            {
                lat = _settings.WeatherLatitude.Value;
                lon = _settings.WeatherLongitude.Value;
                locName = _settings.WeatherResolvedLocation;
            }
            else
            {
                WeatherDescText.Text = "Đang tải...";
                var resolved = await WeatherService.ResolveLocationAsync(_settings.WeatherCity, ct);
                lat = resolved.Lat;
                lon = resolved.Lon;
                locName = resolved.LocationName;
                _settings.WeatherLatitude = lat;
                _settings.WeatherLongitude = lon;
                _settings.WeatherResolvedLocation = locName;
                LinuxSettingsService.Save(_settings);
                _settingsWindow?.UpdateResolvedLocationStatus(locName);
            }

            var info = await WeatherService.FetchWeatherAsync(lat, lon, locName, ct);
            if (ct.IsCancellationRequested) return;

            _lastWeather = info;
            WeatherIconHost.Content = UbuntuWeatherIconFactory.CreateIcon(info.WeatherCode, info.IsDay);
            WeatherTempText.Text = info.TemperatureDisplay;
            WeatherDescText.Text = info.Description;
            WeatherLocationText.Text = $"{info.LocationName} · {info.UpdatedAt:HH:mm}";
            WeatherDetailsText.Text = info.DetailsDisplay;
            WeatherRangeText.Text = info.RangeDisplay;

            // Sync Circle & Cultural weather capsules
            CircleWeatherIconHost.Content = UbuntuWeatherIconFactory.CreateIcon(info.WeatherCode, info.IsDay);
            CircleWeatherText.Text = $"{info.TemperatureDisplay} · {info.Description}";
            BlocWeatherIconHost.Content = UbuntuWeatherIconFactory.CreateIcon(info.WeatherCode, info.IsDay);
            BlocWeatherText.Text = $"{info.TemperatureDisplay} · {info.Description}";
            ScrollWeatherIconHost.Content = UbuntuWeatherIconFactory.CreateIcon(info.WeatherCode, info.IsDay);
            ScrollWeatherText.Text = $"{info.TemperatureDisplay} · {info.Description}";
            MoonWeatherIconHost.Content = UbuntuWeatherIconFactory.CreateIcon(info.WeatherCode, info.IsDay);
            MoonWeatherText.Text = $"{info.TemperatureDisplay} · {info.Description}";

            RenderForecastStrip();
        }
        catch (OperationCanceledException) { }
        catch
        {
            if (_lastWeather is null)
            {
                WeatherTempText.Text = "--°C";
                WeatherDescText.Text = "Không có mạng";
                WeatherLocationText.Text = "Bấm ↻ để thử lại";
                CircleWeatherText.Text = "--°C";
            }
        }
    }

    private void RenderForecastStrip()
    {
        WeatherForecastGrid.Children.Clear();
        if (_lastWeather?.DailyForecast is null || _lastWeather.DailyForecast.Count == 0)
        {
            WeatherForecastBorder.IsVisible = false;
            return;
        }

        foreach (var day in _lastWeather.DailyForecast.Take(5))
        {
            string dayLabel = day.Date.Date == DateTime.Today ? "H.nay" : day.Date.DayOfWeek switch
            {
                DayOfWeek.Monday => "T2",
                DayOfWeek.Tuesday => "T3",
                DayOfWeek.Wednesday => "T4",
                DayOfWeek.Thursday => "T5",
                DayOfWeek.Friday => "T6",
                DayOfWeek.Saturday => "T7",
                _ => "CN"
            };
            string rainLabel = $"{day.RainProbabilityPercent}%";
            string rangeLabel = $"{Math.Round(day.MinTempC):0}°/{Math.Round(day.MaxTempC):0}°";

            var col = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                Spacing = 1.5,
                Margin = new Thickness(2, 0)
            };
            col.Children.Add(new TextBlock
            {
                Text = dayLabel,
                FontSize = 9.2,
                FontWeight = FontWeight.Bold,
                Foreground = GetWidgetBrush("TextSecondaryBrush"),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            col.Children.Add(new Viewbox
            {
                Width = 20,
                Height = 20,
                Child = UbuntuWeatherIconFactory.CreateIcon(day.WeatherCode, isDay: true)
            });
            col.Children.Add(new TextBlock
            {
                Text = rainLabel,
                FontSize = 8.4,
                FontWeight = FontWeight.SemiBold,
                Foreground = GetWidgetBrush("ReminderBrush"),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            col.Children.Add(new TextBlock
            {
                Text = rangeLabel,
                FontSize = 9.0,
                FontWeight = FontWeight.SemiBold,
                Foreground = GetWidgetBrush("TextPrimaryBrush"),
                HorizontalAlignment = HorizontalAlignment.Center
            });

            var cell = new Border
            {
                Background = GetWidgetBrush("WidgetCardBrush"),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(3, 4),
                Margin = new Thickness(2, 0),
                Child = col
            };
            ToolTip.SetTip(cell, $"{day.Date:dd/MM}: {rangeLabel} · Khả năng mưa {rainLabel}");
            WeatherForecastGrid.Children.Add(cell);
        }

        WeatherForecastBorder.IsVisible = _isForecastExpanded;
    }

    private void ToggleForecast_Click(object? s, RoutedEventArgs e)
    {
        _isForecastExpanded = !_isForecastExpanded;
        WeatherForecastToggleBtn.Background = GetWidgetBrush(_isForecastExpanded ? "AccentSoftBrush" : "HeaderBgBrush");
        RenderForecastStrip();
    }

    // =========================================================================
    // PREVIEW / COMMIT / RESTORE / BACKUP HOOKS FOR SETTINGSWINDOW
    // =========================================================================

    public void PreviewSettings(
        WidgetShapeStyle shapeStyle,
        WidgetDisplayMode displayMode,
        WidgetTheme theme,
        WidgetLayerMode layerMode,
        double opacity,
        double textOpacity,
        WidgetFrameStyle frameStyle,
        WidgetFontStyle fontStyle,
        WidgetSizeScale sizeScale,
        WidgetBackgroundMode bgMode,
        int fixedBgIdx,
        double bgOpacity,
        ReminderAlertPosition alertPos,
        ReminderViewFilter remFilter,
        bool dndMode,
        bool enableDesktopEffects,
        bool enableCelebrationSound,
        double celebrationVolume,
        bool showDailyProverb)
    {
        bool modeChanged = _settings.DisplayMode != displayMode;
        _settings.ShapeStyle = shapeStyle;
        _settings.DisplayMode = displayMode;
        _settings.ShowDailyProverb = showDailyProverb;
        if (modeChanged) _settings.IsBlocMonthExpanded = displayMode == WidgetDisplayMode.FullCalendar;
        _settings.Theme = theme;
        _settings.LayerMode = layerMode;
        _settings.Opacity = Math.Clamp(opacity, 0.0, 1.0);
        _settings.TextOpacity = Math.Clamp(textOpacity, 0.25, 1.0);
        _settings.FrameStyle = frameStyle;
        _settings.FontStyle = fontStyle;
        _settings.SizeScale = sizeScale;
        _settings.BackgroundMode = bgMode;
        _settings.FixedBackgroundIndex = Math.Clamp(fixedBgIdx, 1, UbuntuBackgroundService.TotalCount);
        _settings.BackgroundOpacity = Math.Clamp(bgOpacity, 0.15, 0.85);
        _settings.ReminderAlertPosition = alertPos;
        _settings.ReminderViewFilter = remFilter;
        _settings.DoNotDisturbMode = dndMode;
        _settings.EnableDesktopCelebrationEffects = enableDesktopEffects;
        _settings.EnableCelebrationSound = enableCelebrationSound;
        _settings.CelebrationVolume = Math.Clamp(celebrationVolume, 0.10, 1.0);
        _celebrationOverlay?.UpdateSoundVolume(_settings.CelebrationVolume);

        if (bgMode == WidgetBackgroundMode.Fixed) _activeBackgroundIndex = _settings.FixedBackgroundIndex;

        ApplySettingsToUi(syncSettingsWindow: false);
        UpdateSelectedDayDetails(_selectedDate);
        UpdateReminderFormSelectors();

        if (ModeUsesWeather(_settings.DisplayMode) && _lastWeather is null)
            _ = RefreshWeatherAsync(forceResolveLocation: false);
    }

    public int ShuffleBackgroundPreview()
    {
        _settings.BackgroundMode = WidgetBackgroundMode.Random;
        _activeBackgroundIndex = UbuntuBackgroundService.PickRandomIndex(_activeBackgroundIndex);
        ApplyBackgroundVisual();
        return _activeBackgroundIndex;
    }

    public void PreviewDetectCurrentLocation()
    {
        _settings.WeatherCity = string.Empty;
        _settings.WeatherLatitude = null;
        _settings.WeatherLongitude = null;
        _settings.WeatherResolvedLocation = null;
        _lastWeather = null;
        _ = RefreshWeatherAsync(forceResolveLocation: true);
    }

    public void CommitSettings(
        WidgetShapeStyle shapeStyle,
        WidgetDisplayMode displayMode,
        WidgetTheme theme,
        WidgetLayerMode layerMode,
        double opacity,
        double textOpacity,
        WidgetFrameStyle frameStyle,
        WidgetFontStyle fontStyle,
        WidgetSizeScale sizeScale,
        bool autostart,
        string weatherCity,
        WidgetBackgroundMode bgMode,
        int fixedBgIdx,
        double bgOpacity,
        ReminderAlertPosition alertPos,
        ReminderViewFilter remFilter,
        string customFolder,
        bool autoGCal,
        bool dndMode,
        bool enableDesktopEffects,
        bool enableCelebrationSound,
        double celebrationVolume,
        bool showDailyProverb)
    {
        bool cityChanged = !string.Equals(_settings.WeatherCity ?? string.Empty, weatherCity, StringComparison.OrdinalIgnoreCase);
        bool folderChanged = !string.Equals(_settings.CustomRemindersFolder ?? string.Empty, customFolder ?? string.Empty, StringComparison.OrdinalIgnoreCase);

        PreviewSettings(shapeStyle, displayMode, theme, layerMode, opacity, textOpacity, frameStyle, fontStyle, sizeScale, bgMode, fixedBgIdx, bgOpacity, alertPos, remFilter, dndMode, enableDesktopEffects, enableCelebrationSound, celebrationVolume, showDailyProverb);

        _settings.CustomRemindersFolder = (customFolder ?? string.Empty).Trim();
        _settings.AutoOpenGoogleCalendarOnAdd = autoGCal;
        if (folderChanged)
        {
            _reminderService.SwitchStorageFolder(_settings.CustomRemindersFolder);
            BuildCalendarMonth();
            UpdateSelectedDayDetails(_selectedDate);
        }

        if (_settings.StartWithWindows != autostart)
        {
            _settings.StartWithWindows = autostart;
            LinuxSettingsService.SetAutostartEnabled(autostart);
        }

        if (cityChanged)
        {
            _settings.WeatherCity = weatherCity;
            _settings.WeatherLatitude = null;
            _settings.WeatherLongitude = null;
            _settings.WeatherResolvedLocation = null;
            _lastWeather = null;
        }

        LinuxSettingsService.Save(_settings);
        if (ModeUsesWeather(_settings.DisplayMode) && (cityChanged || _lastWeather is null))
            _ = RefreshWeatherAsync(forceResolveLocation: cityChanged);
    }

    public void RestoreSettingsSnapshot(AppSettings snap, int origBg)
    {
        _settings.ShapeStyle = snap.ShapeStyle;
        _settings.ShowDailyProverb = snap.ShowDailyProverb;
        _settings.DisplayMode = snap.DisplayMode;
        _settings.IsBlocMonthExpanded = snap.IsBlocMonthExpanded;
        _settings.Theme = snap.Theme;
        _settings.LayerMode = snap.LayerMode;
        _settings.Opacity = snap.Opacity;
        _settings.TextOpacity = snap.TextOpacity;
        _settings.FrameStyle = snap.FrameStyle;
        _settings.FontStyle = snap.FontStyle;
        _settings.SizeScale = snap.SizeScale;
        _settings.BackgroundMode = snap.BackgroundMode;
        _settings.FixedBackgroundIndex = snap.FixedBackgroundIndex;
        _settings.BackgroundOpacity = snap.BackgroundOpacity;
        _settings.ReminderAlertPosition = snap.ReminderAlertPosition;
        _settings.ReminderViewFilter = snap.ReminderViewFilter;
        _settings.CustomRemindersFolder = snap.CustomRemindersFolder;
        _settings.AutoOpenGoogleCalendarOnAdd = snap.AutoOpenGoogleCalendarOnAdd;
        _settings.DoNotDisturbMode = snap.DoNotDisturbMode;
        _settings.EnableDesktopCelebrationEffects = snap.EnableDesktopCelebrationEffects;
        _settings.EnableCelebrationSound = snap.EnableCelebrationSound;
        _settings.CelebrationVolume = snap.CelebrationVolume;
        _activeBackgroundIndex = origBg;

        LinuxSettingsService.Save(_settings);
        ApplySettingsToUi(syncSettingsWindow: false);
        UpdateSelectedDayDetails(_selectedDate);
    }

    public void ApplyImportedBackup(AppBackupPayload payload)
    {
        var s = payload.Settings;
        _settings.ShapeStyle = s.ShapeStyle;
        _settings.ShowDailyProverb = s.ShowDailyProverb;
        _settings.DisplayMode = s.DisplayMode;
        _settings.IsBlocMonthExpanded = s.IsBlocMonthExpanded;
        _settings.Theme = s.Theme;
        _settings.LayerMode = s.LayerMode;
        _settings.Opacity = s.Opacity;
        _settings.TextOpacity = s.TextOpacity;
        _settings.FrameStyle = s.FrameStyle;
        _settings.FontStyle = s.FontStyle;
        _settings.SizeScale = s.SizeScale;
        _settings.WeatherCity = s.WeatherCity;
        _settings.WeatherLatitude = s.WeatherLatitude;
        _settings.WeatherLongitude = s.WeatherLongitude;
        _settings.WeatherResolvedLocation = s.WeatherResolvedLocation;
        _settings.BackgroundMode = s.BackgroundMode;
        _settings.FixedBackgroundIndex = s.FixedBackgroundIndex;
        _settings.BackgroundOpacity = s.BackgroundOpacity;
        _settings.ReminderAlertPosition = s.ReminderAlertPosition;
        _settings.ReminderViewFilter = s.ReminderViewFilter;
        _settings.AutoOpenGoogleCalendarOnAdd = s.AutoOpenGoogleCalendarOnAdd;
        _settings.DoNotDisturbMode = s.DoNotDisturbMode;
        _settings.EnableDesktopCelebrationEffects = s.EnableDesktopCelebrationEffects;
        _settings.EnableCelebrationSound = s.EnableCelebrationSound;
        _settings.CelebrationVolume = s.CelebrationVolume;

        if (payload.Reminders is not null)
            _reminderService.MergeFromCloud(payload.Reminders);

        LinuxSettingsService.Save(_settings);
        ApplySettingsToUi(syncSettingsWindow: true);
        BuildCalendarMonth();
        UpdateSelectedDayDetails(_selectedDate);
    }

    // =========================================================================
    // UI EVENT HANDLERS
    // =========================================================================

    public void TriggerDesktopCelebration(UbuntuCelebrationMode mode, double durationSeconds = 18.0)
    {
        if (mode == UbuntuCelebrationMode.None) return;
        StopDesktopCelebration();

        _celebrationOverlay = new UbuntuCelebrationOverlay(
            mode,
            durationSeconds,
            enableSound: _settings.EnableCelebrationSound,
            soundVolume: _settings.CelebrationVolume);
        _celebrationOverlay.Closed += (_, _) => _celebrationOverlay = null;
        _celebrationOverlay.Show();
    }

    public void StopDesktopCelebration()
    {
        if (_celebrationOverlay is null) return;
        var overlay = _celebrationOverlay;
        _celebrationOverlay = null;
        overlay.BeginSmoothStop();
    }

    private void CheckAutoCelebrationSchedule()
    {
        if (!_settings.EnableDesktopCelebrationEffects || _settings.DoNotDisturbMode) return;
        if (_celebrationOverlay is not null) return;

        DateTime now = DateTime.Now;
        string? slotKey = UbuntuCelebrationOverlay.GetAutoCelebrationSlotKey(now, _cachedTodayLunar, out var mode);
        if (string.IsNullOrEmpty(slotKey) || mode == UbuntuCelebrationMode.None) return;
        if (string.Equals(_lastAutoCelebrationSlotKey, slotKey, StringComparison.Ordinal)) return;

        _lastAutoCelebrationSlotKey = slotKey;
        TriggerDesktopCelebration(mode, 18.0);
    }

    public void SetAutoCheckUpdates(bool enable)
    {
        _settings.AutoCheckUpdates = enable;
        LinuxSettingsService.Save(_settings);
    }

    public async Task<(bool Success, bool HasUpdate, string Message)> CheckForUpdatesAsync(bool manualTrigger)
    {
        if (!manualTrigger && (!_settings.AutoCheckUpdates || _settings.DoNotDisturbMode))
            return (true, false, string.Empty);

        _lastAutoUpdateCheckUtc = DateTime.UtcNow;
        var (ok, update, msg) = await UpdateService.CheckForUpdateAsync();
        if (!ok || update is null) return (ok, false, msg);

        if (!manualTrigger &&
            string.Equals(_settings.SkippedUpdateVersion, update.TagName, StringComparison.OrdinalIgnoreCase))
        {
            return (true, false, $"Đã bỏ qua phiên bản {update.TagName}.");
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (_updatePromptWindow is not null)
            {
                _updatePromptWindow.Activate();
                return;
            }
            _updatePromptWindow = new UpdatePromptWindow(update, skippedTag =>
            {
                _settings.SkippedUpdateVersion = skippedTag;
                LinuxSettingsService.Save(_settings);
            })
            {
                FontFamily = FontFamily
            };
            _updatePromptWindow.Closed += (_, _) => _updatePromptWindow = null;
            _updatePromptWindow.Show();
        });
        return (true, true, msg);
    }

    private void CheckUpdates_Click(object? s, RoutedEventArgs e) => _ = CheckForUpdatesAsync(manualTrigger: true);

    private void TriggerTetEffect_Click(object? s, RoutedEventArgs e) => TriggerDesktopCelebration(UbuntuCelebrationMode.TetFireworks, 18.0);
    private void Trigger30AprilEffect_Click(object? s, RoutedEventArgs e) => TriggerDesktopCelebration(UbuntuCelebrationMode.Reunification30AprilFireworks, 18.0);
    private void TriggerMidAutumnEffect_Click(object? s, RoutedEventArgs e) => TriggerDesktopCelebration(UbuntuCelebrationMode.MidAutumnMoonLanterns, 20.0);
    private void TriggerChristmasEffect_Click(object? s, RoutedEventArgs e) => TriggerDesktopCelebration(UbuntuCelebrationMode.ChristmasSnowfall, 20.0);
    private void StopCelebration_Click(object? s, RoutedEventArgs e) => StopDesktopCelebration();

    private void OpenDateLookup_Click(object? s, RoutedEventArgs e) => OpenDateLookupWindow();

    private void OpenDateLookupWindow()
    {
        if (_lookupWindow is not null)
        {
            _lookupWindow.Activate();
            return;
        }
        _lookupWindow = new DateLookupWindow(_selectedDate, targetSolar =>
        {
            _selectedDate = targetSolar.Date;
            _displayedMonth = new DateTime(targetSolar.Year, targetSolar.Month, 1);
            _circleMiniMonth = _displayedMonth;
            BuildCalendarMonth();
            UpdateSelectedDayDetails(_selectedDate);
        })
        {
            FontFamily = FontFamily
        };
        _lookupWindow.Closed += (_, _) => _lookupWindow = null;
        _lookupWindow.Show();
    }

    private void ToggleDnd_Click(object? s, RoutedEventArgs e) => ToggleDndMode();

    private void ToggleDndMode()
    {
        _settings.DoNotDisturbMode = !_settings.DoNotDisturbMode;
        LinuxSettingsService.Save(_settings);
        SyncDndVisuals();
        _settingsWindow?.SyncFromSettings(_settings);
    }

    private void QuickShuffleBg_Click(object? s, RoutedEventArgs e)
    {
        if (_settings.BackgroundMode == WidgetBackgroundMode.None) return;
        _activeBackgroundIndex = UbuntuBackgroundService.PickRandomIndex(_activeBackgroundIndex);
        if (_settings.BackgroundMode == WidgetBackgroundMode.Fixed)
        {
            _settings.FixedBackgroundIndex = _activeBackgroundIndex;
            LinuxSettingsService.Save(_settings);
        }
        ApplyBackgroundVisual();
    }

    private void LockButton_Click(object? s, RoutedEventArgs e)
    {
        _settings.IsPositionLocked = !_settings.IsPositionLocked;
        if (_positionTrackingEnabled && IsVisible)
        {
            _settings.Left = Position.X;
            _settings.Top = Position.Y;
            _hasPendingPositionSave = false;
        }
        LinuxSettingsService.Save(_settings);
        ApplySettingsToUi();
    }

    private void ToggleMonthCard_Click(object? s, RoutedEventArgs e)
    {
        _settings.IsBlocMonthExpanded = !_settings.IsBlocMonthExpanded;
        LinuxSettingsService.Save(_settings);
        ApplyDisplayModeLayout();
    }

    private void SettingsButton_Click(object? s, RoutedEventArgs e) => OpenSettingsWindow();

    private void OpenSettingsWindow()
    {
        if (_settingsWindow is not null)
        {
            _settingsWindow.SyncFromSettings(_settings);
            _settingsWindow.Activate();
            return;
        }
        _settingsWindow = new SettingsWindow(this);
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
    }

    private void HideButton_Click(object? s, RoutedEventArgs e)
    {
        FlushWindowPositionSave(forceCurrentPosition: true);
        Hide();
    }

    private void ExitMenu_Click(object? s, RoutedEventArgs e) => ExitApplication();
    private void PrevDay_Click(object? s, RoutedEventArgs e) => NavigateDay(-1);
    private void NextDay_Click(object? s, RoutedEventArgs e) => NavigateDay(1);

    private void NavigateDay(int delta)
    {
        DateTime next = _selectedDate.AddDays(delta);
        _selectedDate = next;
        _blocProverbExtraOffset = 0;
        if (next.Month != _displayedMonth.Month || next.Year != _displayedMonth.Year)
        {
            _displayedMonth = new DateTime(next.Year, next.Month, 1);
            BuildCalendarMonth();
        }
        _circleMiniMonth = new DateTime(next.Year, next.Month, 1);
        UpdateSelectedDayDetails(_selectedDate);
    }

    private void TodayButton_Click(object? s, RoutedEventArgs e) => JumpToToday();

    private void JumpToToday()
    {
        _currentToday = DateTime.Today;
        _cachedTodayLunar = LunarCalendarEngine.GetLunarDate(_currentToday);
        _selectedDate = _currentToday;
        _displayedMonth = new DateTime(_currentToday.Year, _currentToday.Month, 1);
        _circleMiniMonth = _displayedMonth;
        BuildCalendarMonth();
        UpdateSelectedDayDetails(_selectedDate);
    }

    private void PrevMonth_Click(object? s, RoutedEventArgs e) { _displayedMonth = _displayedMonth.AddMonths(-1); BuildCalendarMonth(); }
    private void NextMonth_Click(object? s, RoutedEventArgs e) { _displayedMonth = _displayedMonth.AddMonths(1); BuildCalendarMonth(); }

    private void JumpToSelectedMonthYear_Click(object? s, RoutedEventArgs e)
    {
        int m = MonthSelectCombo.SelectedIndex + 1;
        int y = YearSelectCombo.SelectedItem is int yr ? yr : _displayedMonth.Year;
        if (m is >= 1 and <= 12 && y is >= 1950 and <= 2099)
        {
            _displayedMonth = new DateTime(y, m, 1);
            BuildCalendarMonth();
        }
    }

    private void CalendarGrid_PointerWheelChanged(object? s, PointerWheelEventArgs e)
    {
        if (e.Delta.Y > 0) _displayedMonth = _displayedMonth.AddMonths(-1);
        else if (e.Delta.Y < 0) _displayedMonth = _displayedMonth.AddMonths(1);
        BuildCalendarMonth();
    }

    private void DetectCurrentLocation_Click(object? s, RoutedEventArgs e) => PreviewDetectCurrentLocation();
    private void RefreshWeather_Click(object? s, RoutedEventArgs e) => _ = RefreshWeatherAsync(forceResolveLocation: false);

    // --- Main Form Reminders ---

    private void ToggleReminders_Click(object? s, RoutedEventArgs e)
    {
        _settings.IsRemindersCollapsed = !_settings.IsRemindersCollapsed;
        if (_settings.IsRemindersCollapsed)
        {
            AddReminderForm.IsVisible = false;
            CancelEditingState();
        }
        LinuxSettingsService.Save(_settings);
        ApplyRemindersCollapsedVisual();
    }

    private void ToggleAddReminder_Click(object? s, RoutedEventArgs e)
    {
        ReminderErrorText.IsVisible = false;
        CancelEditingState();
        ReminderTitleBox.Text = string.Empty;
        if (_settings.IsRemindersCollapsed)
        {
            _settings.IsRemindersCollapsed = false;
            LinuxSettingsService.Save(_settings);
            ApplyRemindersCollapsedVisual();
            AddReminderForm.IsVisible = true;
            FocusReminderTitleBox();
            return;
        }
        AddReminderForm.IsVisible = !AddReminderForm.IsVisible;
        if (AddReminderForm.IsVisible) FocusReminderTitleBox();
    }

    private void FocusReminderTitleBox()
    {
        Activate();
        Dispatcher.UIThread.Post(() => ReminderTitleBox.Focus(), DispatcherPriority.Input);
    }

    private void ReminderInput_KeyDown(object? s, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { e.Handled = true; SaveReminder_Click(s, e); }
        else if (e.Key == Key.Escape) { e.Handled = true; CancelAddReminder_Click(s, e); }
    }

    private void CancelAddReminder_Click(object? s, RoutedEventArgs e)
    {
        AddReminderForm.IsVisible = false;
        ReminderTitleBox.Text = string.Empty;
        ReminderErrorText.IsVisible = false;
        CancelEditingState();
    }

    private void RemSolarBtn_Click(object? s, RoutedEventArgs e) { _newReminderCalendarType = ReminderCalendarType.Solar; UpdateReminderFormSelectors(); }
    private void RemLunarBtn_Click(object? s, RoutedEventArgs e) { _newReminderCalendarType = ReminderCalendarType.Lunar; UpdateReminderFormSelectors(); }
    private void RecNoneBtn_Click(object? s, RoutedEventArgs e) { _newReminderRecurrence = ReminderRecurrence.None; UpdateReminderFormSelectors(); }
    private void RecMonthlyBtn_Click(object? s, RoutedEventArgs e) { _newReminderRecurrence = ReminderRecurrence.Monthly; UpdateReminderFormSelectors(); }
    private void RecYearlyBtn_Click(object? s, RoutedEventArgs e) { _newReminderRecurrence = ReminderRecurrence.Yearly; UpdateReminderFormSelectors(); }

    private void UpdateReminderFormSelectors()
    {
        var active = GetWidgetBrush("AccentSoftBrush");
        var normal = GetWidgetBrush("HeaderBgBrush");
        RemSolarBtn.Background = _newReminderCalendarType == ReminderCalendarType.Solar ? active : normal;
        RemLunarBtn.Background = _newReminderCalendarType == ReminderCalendarType.Lunar ? active : normal;
        RecNoneBtn.Background = _newReminderRecurrence == ReminderRecurrence.None ? active : normal;
        RecMonthlyBtn.Background = _newReminderRecurrence == ReminderRecurrence.Monthly ? active : normal;
        RecYearlyBtn.Background = _newReminderRecurrence == ReminderRecurrence.Yearly ? active : normal;
        UpdateReminderPreview();
        UpdateCircleRemToggleLabels();
    }

    private void UpdateReminderPreview()
    {
        var lunar = LunarCalendarEngine.GetLunarDate(_selectedDate);
        ReminderPreviewText.Text = _newReminderCalendarType == ReminderCalendarType.Solar
            ? $"Ngày {_selectedDate:dd/MM/yyyy} (DL)"
            : $"Ngày {lunar.Day}/{lunar.MonthName}/{lunar.Year} (ÂL)";
    }

    private void SaveReminder_Click(object? s, RoutedEventArgs e)
    {
        UbuntuImeHelper.CommitPendingPreedit(ReminderTitleBox);
        ReminderErrorText.IsVisible = false;

        string title = (ReminderTitleBox.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            ReminderErrorText.Text = "Vui lòng nhập nội dung nhắc việc.";
            ReminderErrorText.IsVisible = true;
            FocusReminderTitleBox();
            return;
        }

        string? timeText = ReadSelectedTime(ReminderHourCombo, ReminderMinuteCombo);
        SaveOrUpdateReminderCore(title, timeText);

        ReminderTitleBox.Text = string.Empty;
        AddReminderForm.IsVisible = false;
        CancelEditingState();
    }

    // --- Circular In-Dial Reminder & Mini Calendar Handlers ---

    private void CircleToggleReminderOverlay_Click(object? s, RoutedEventArgs e)
    {
        bool open = !CircleReminderOverlay.IsVisible;
        CircleReminderOverlay.IsVisible = open;
        CircleMainContent.IsVisible = !open;
        CircleMiniCalendarPanel.IsVisible = false;
        if (open)
        {
            CancelEditingState();
            CircleRemTitleBox.Text = string.Empty;
            CircleRemErrorText.IsVisible = false;
            UpdateCircleRemToggleLabels();
            RefreshSelectedDayReminders();
            Dispatcher.UIThread.Post(() => CircleRemTitleBox.Focus(), DispatcherPriority.Input);
        }
    }

    private void CircleCloseReminderOverlay_Click(object? s, RoutedEventArgs e)
    {
        CircleReminderOverlay.IsVisible = false;
        CircleMiniCalendarPanel.IsVisible = false;
        CircleMainContent.IsVisible = true;
        CancelEditingState();
    }

    private void CircleToggleMiniCal_Click(object? s, RoutedEventArgs e)
    {
        CircleMiniCalendarPanel.IsVisible = !CircleMiniCalendarPanel.IsVisible;
        if (CircleMiniCalendarPanel.IsVisible)
        {
            _circleMiniMonth = new DateTime(_selectedDate.Year, _selectedDate.Month, 1);
            BuildCircleMiniCalendar();
        }
    }

    private void CircleMiniPrevMonth_Click(object? s, RoutedEventArgs e) { _circleMiniMonth = _circleMiniMonth.AddMonths(-1); BuildCircleMiniCalendar(); }
    private void CircleMiniNextMonth_Click(object? s, RoutedEventArgs e) { _circleMiniMonth = _circleMiniMonth.AddMonths(1); BuildCircleMiniCalendar(); }

    private void CircleToggleCalType_Click(object? s, RoutedEventArgs e)
    {
        _newReminderCalendarType = _newReminderCalendarType == ReminderCalendarType.Solar
            ? ReminderCalendarType.Lunar
            : ReminderCalendarType.Solar;
        UpdateReminderFormSelectors();
    }

    private void CircleCycleRecurrence_Click(object? s, RoutedEventArgs e)
    {
        _newReminderRecurrence = _newReminderRecurrence switch
        {
            ReminderRecurrence.None => ReminderRecurrence.Monthly,
            ReminderRecurrence.Monthly => ReminderRecurrence.Yearly,
            _ => ReminderRecurrence.None
        };
        UpdateReminderFormSelectors();
    }

    private void UpdateCircleRemToggleLabels()
    {
        CircleCalTypeBtn.Content = _newReminderCalendarType == ReminderCalendarType.Solar ? "Dương" : "Âm";
        CircleRecTypeBtn.Content = _newReminderRecurrence switch
        {
            ReminderRecurrence.Monthly => "Tháng",
            ReminderRecurrence.Yearly => "Năm",
            _ => "1 lần"
        };
    }

    private void CircleRemInput_KeyDown(object? s, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { e.Handled = true; CircleSaveReminder_Click(s, e); }
        else if (e.Key == Key.Escape) { e.Handled = true; CircleCloseReminderOverlay_Click(s, e); }
    }

    private void CircleSaveReminder_Click(object? s, RoutedEventArgs e)
    {
        UbuntuImeHelper.CommitPendingPreedit(CircleRemTitleBox);
        CircleRemErrorText.IsVisible = false;

        string title = (CircleRemTitleBox.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            CircleRemErrorText.Text = "Vui lòng nhập nội dung nhắc việc.";
            CircleRemErrorText.IsVisible = true;
            Dispatcher.UIThread.Post(() => CircleRemTitleBox.Focus(), DispatcherPriority.Input);
            return;
        }

        string? timeText = ReadSelectedTime(CircleHourCombo, CircleMinuteCombo);
        SaveOrUpdateReminderCore(title, timeText);

        CircleRemTitleBox.Text = string.Empty;
        CancelEditingState();
    }

    private void SaveOrUpdateReminderCore(string title, string? timeText)
    {
        var lunar = LunarCalendarEngine.GetLunarDate(_selectedDate);
        DateTime now = DateTime.Now;

        if (!string.IsNullOrEmpty(_editingReminderId))
        {
            int year = _newReminderCalendarType == ReminderCalendarType.Solar ? _selectedDate.Year : lunar.Year;
            int month = _newReminderCalendarType == ReminderCalendarType.Solar ? _selectedDate.Month : lunar.Month;
            int day = _newReminderCalendarType == ReminderCalendarType.Solar ? _selectedDate.Day : lunar.Day;
            bool isLeap = _newReminderCalendarType == ReminderCalendarType.Lunar && lunar.IsLeapMonth;

            var probe = new ReminderItem
            {
                Id = _editingReminderId,
                Title = title,
                CalendarType = _newReminderCalendarType,
                Recurrence = _newReminderRecurrence,
                Year = year,
                Month = month,
                Day = day,
                IsLeapMonth = isLeap,
                RemindTime = timeText
            };
            string? notifiedDate = ReminderService.ShouldSuppressImmediateAlertOnCreate(probe, now, _cachedTodayLunar)
                ? now.ToString("yyyy-MM-dd")
                : null;

            _reminderService.Update(
                _editingReminderId, title, _newReminderCalendarType, _newReminderRecurrence,
                year, month, day, isLeap, timeText, notifiedDate);
        }
        else
        {
            var item = new ReminderItem
            {
                Title = title,
                CalendarType = _newReminderCalendarType,
                Recurrence = _newReminderRecurrence,
                Year = _newReminderCalendarType == ReminderCalendarType.Solar ? _selectedDate.Year : lunar.Year,
                Month = _newReminderCalendarType == ReminderCalendarType.Solar ? _selectedDate.Month : lunar.Month,
                Day = _newReminderCalendarType == ReminderCalendarType.Solar ? _selectedDate.Day : lunar.Day,
                IsLeapMonth = _newReminderCalendarType == ReminderCalendarType.Lunar && lunar.IsLeapMonth,
                RemindTime = timeText
            };

            if (ReminderService.ShouldSuppressImmediateAlertOnCreate(item, now, _cachedTodayLunar))
                item.LastNotifiedDate = now.ToString("yyyy-MM-dd");

            _reminderService.Add(item);
            if (_settings.AutoOpenGoogleCalendarOnAdd) CloudSyncHelper.OpenInGoogleCalendar(item);
        }

        BuildCalendarMonth();
        UpdateSelectedDayDetails(_selectedDate);
    }

    // =========================================================================
    // CULTURAL SHAPES (BLOC, VERTICAL SCROLL, MOON PHASE) SYNC & REMINDERS
    // =========================================================================

    private void UpdateCulturalShapesDayData(DateTime solarDate, LunarDate lunar, string weekday, string qualityTag)
    {
        bool isOtherDay = solarDate.Date != _currentToday.Date;
        bool isHolidayOrSun = !string.IsNullOrEmpty(lunar.HolidayName) || solarDate.DayOfWeek == DayOfWeek.Sunday;
        var sundayBrush = GetWidgetBrush("SundayBrush");
        var primaryBrush = GetWidgetBrush("TextPrimaryBrush");
        var secondaryBrush = GetWidgetBrush("TextSecondaryBrush");
        var qualityBrush = lunar.Quality == DayQuality.HoangDao
            ? GetWidgetBrush("HoangDaoBrush")
            : (lunar.Quality == DayQuality.HacDao ? GetWidgetBrush("HacDaoBrush") : secondaryBrush);
        string metaLine = !string.IsNullOrWhiteSpace(lunar.SolarTerm)
            ? $"Tiết {lunar.SolarTerm} · {qualityTag}"
            : qualityTag;

        // 1. Tear-Off Bloc
        BlocYearSpineText.Text = $"{lunar.YearCanChi.ToUpperInvariant()} · {solarDate.Year}";
        BlocSolarMonthYearText.Text = $"THÁNG {solarDate.Month} · {solarDate.Year}";
        BlocWeekdayText.Text = weekday.ToUpperInvariant();
        BlocWeekdayText.Foreground = isHolidayOrSun ? sundayBrush : primaryBrush;
        BlocSolarDayText.Text = solarDate.Day.ToString();
        BlocSolarDayText.Foreground = isHolidayOrSun ? sundayBrush : GetWidgetBrush("BigSolarNumBrush");
        BlocHolidayText.Text = lunar.HolidayName ?? string.Empty;
        BlocHolidayText.IsVisible = !string.IsNullOrEmpty(lunar.HolidayName);
        BlocLunarDayText.Text = lunar.Day.ToString();
        BlocLunarMonthText.Text = $"Thg {lunar.MonthName} {lunar.YearCanChi}";
        BlocLunarCanChiText.Text = $"Ngày {lunar.DayCanChi} · Tháng {lunar.MonthCanChi}";
        BlocSolarTermQualityText.Text = metaLine;
        BlocSolarTermQualityText.Foreground = qualityBrush;
        BlocAuspiciousText.Text = $"Giờ tốt: {lunar.AuspiciousHours}";
        BlocTodayBtn.IsVisible = isOtherDay;
        UpdateBlocProverbText(solarDate, lunar);
        BuildBlocWeekStrip(solarDate);

        // 2. Vertical Scroll
        ScrollWeekdayText.Text = weekday.ToUpperInvariant();
        ScrollWeekdayText.Foreground = isHolidayOrSun ? sundayBrush : GetWidgetBrush("AccentGoldBrush");
        ScrollSolarDayText.Text = solarDate.Day.ToString();
        ScrollSolarDayText.Foreground = isHolidayOrSun ? sundayBrush : GetWidgetBrush("BigSolarNumBrush");
        ScrollSolarMonthText.Text = $"Thg {solarDate.Month} · {solarDate.Year}";
        ScrollHolidayText.Text = lunar.HolidayName ?? string.Empty;
        ScrollHolidayText.IsVisible = !string.IsNullOrEmpty(lunar.HolidayName);
        ScrollLunarDayText.Text = lunar.Day.ToString();
        ScrollLunarMonthText.Text = $"Thg {lunar.MonthName} {lunar.YearCanChi}";
        ScrollLunarCanChiText.Text = $"Ngày {lunar.DayCanChi}";
        ScrollMetaPillText.Text = metaLine;
        ScrollMetaPillText.Foreground = qualityBrush;
        ScrollTodayBtn.IsVisible = isOtherDay;

        // 3. Moon Phase
        var moon = LunarPhaseService.GetPhaseInfo(solarDate, lunar);
        string litPath = LunarPhaseService.BuildLitMoonPathData(69.0, 69.0, 52.0, moon.PhaseProgress);
        if (string.IsNullOrEmpty(litPath))
        {
            MoonLitPath.Data = null;
            MoonLitPath.IsVisible = false;
        }
        else
        {
            MoonLitPath.Data = StreamGeometry.Parse(litPath);
            MoonLitPath.IsVisible = true;
        }
        MoonGlowHalo.Opacity = Math.Clamp(0.12 + (moon.IlluminationPercent / 100.0) * 0.72, 0.12, 0.86);
        MoonPhaseTitleText.Text = $"{moon.PhaseNameVi} · {moon.IlluminationPercent:0}% sáng";
        MoonPhaseNoteText.Text = moon.PoeticNote;
        MoonMetaPillText.Text = metaLine;
        MoonMetaPillText.Foreground = qualityBrush;
        MoonFullCountdownText.Text = moon.DaysToFullMoon == 0 ? "Hôm nay là Rằm!" : $"Rằm: Còn {moon.DaysToFullMoon} ngày";
        MoonNewCountdownText.Text = moon.DaysToNewMoon == 0 ? "Hôm nay Mùng 1!" : $"Mùng 1: Còn {moon.DaysToNewMoon} ngày";
        MoonSolarDayText.Text = solarDate.Day.ToString();
        MoonSolarDayText.Foreground = isHolidayOrSun ? sundayBrush : GetWidgetBrush("BigSolarNumBrush");
        MoonSolarSubText.Text = $"Thg {solarDate.Month} · {solarDate.Year}";
        MoonWeekdayText.Text = !string.IsNullOrEmpty(lunar.HolidayName) ? lunar.HolidayName : weekday;
        MoonWeekdayText.Foreground = isHolidayOrSun ? sundayBrush : secondaryBrush;
        MoonLunarDayText.Text = lunar.Day.ToString();
        MoonLunarMonthText.Text = $"Thg {lunar.MonthName} {lunar.YearCanChi}";
        MoonLunarCanChiText.Text = $"Ngày {lunar.DayCanChi}";
        MoonTodayBtn.IsVisible = isOtherDay;
    }

    private void UpdateBlocProverbText(DateTime solarDate, LunarDate lunar)
    {
        DateTime queryDate = _blocProverbExtraOffset == 0 ? solarDate : solarDate.AddDays(_blocProverbExtraOffset);
        LunarDate queryLunar = _blocProverbExtraOffset == 0 ? lunar : LunarCalendarEngine.GetLunarDate(queryDate);
        var proverb = VietnameseProverbService.GetForDate(queryDate, queryLunar);
        string quote = $"“{proverb.Text}”";
        string source = $"— {proverb.Source}";
        BlocProverbText.Text = quote;
        BlocProverbSourceText.Text = source;
        MainProverbText.Text = quote;
        MainProverbSourceText.Text = source;
        MoonProverbText.Text = quote;
        MoonProverbSourceText.Text = source;
    }

    private void BuildBlocWeekStrip(DateTime anchorDate)
    {
        BlocWeekDaysGrid.Children.Clear();
        var (weekStart, _) = ReminderService.GetWeekBounds(anchorDate);
        string[] dayLabels = ["T2", "T3", "T4", "T5", "T6", "T7", "CN"];

        var accentGold = GetWidgetBrush("AccentGoldBrush");
        var sundayBrush = GetWidgetBrush("SundayBrush");
        var primaryBrush = GetWidgetBrush("TextPrimaryBrush");
        var mutedBrush = GetWidgetBrush("TextMutedBrush");
        var todayBg = GetWidgetBrush("TodayCellBgBrush");
        var selectedBg = GetWidgetBrush("CellSelectedBrush");
        var reminderBrush = GetWidgetBrush("ReminderBrush");

        for (int i = 0; i < 7; i++)
        {
            DateTime dt = weekStart.AddDays(i);
            LunarDate ld = LunarCalendarEngine.GetLunarDate(dt);
            bool isToday = dt.Date == _currentToday.Date;
            bool isSelected = dt.Date == _selectedDate.Date;
            bool isSunOrHol = dt.DayOfWeek == DayOfWeek.Sunday || !string.IsNullOrEmpty(ld.HolidayName);
            bool hasReminder = _reminderService.GetRemindersForDate(dt, ld).Count > 0;

            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Spacing = 0.5 };
            stack.Children.Add(new TextBlock
            {
                Text = dayLabels[i],
                FontSize = 7.6,
                FontWeight = FontWeight.Bold,
                Foreground = i == 6 ? sundayBrush : mutedBrush,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            stack.Children.Add(new TextBlock
            {
                Text = dt.Day.ToString(),
                FontSize = 11.4,
                FontWeight = isSelected || isToday ? FontWeight.Bold : FontWeight.SemiBold,
                Foreground = isSunOrHol ? sundayBrush : primaryBrush,
                HorizontalAlignment = HorizontalAlignment.Center
            });

            var lunarRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Spacing = 2 };
            lunarRow.Children.Add(new TextBlock
            {
                Text = ld.Day == 1 ? $"1/{ld.Month}" : ld.Day.ToString(),
                FontSize = 7.6,
                FontWeight = ld.Day is 1 or 15 ? FontWeight.Bold : FontWeight.Normal,
                Foreground = ld.Day is 1 or 15 ? sundayBrush : mutedBrush
            });
            if (hasReminder)
            {
                lunarRow.Children.Add(new Avalonia.Controls.Shapes.Ellipse
                {
                    Width = 3.5,
                    Height = 3.5,
                    Fill = reminderBrush,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            stack.Children.Add(lunarRow);

            var cellBorder = new Border
            {
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(1, 3),
                Margin = new Thickness(1, 0),
                Background = isToday ? todayBg : (isSelected ? selectedBg : Brushes.Transparent),
                BorderBrush = isSelected || isToday ? accentGold : Brushes.Transparent,
                BorderThickness = new Thickness(isSelected || isToday ? 1.1 : 0),
                Child = stack
            };

            DateTime capturedDate = dt;
            var btn = new Button
            {
                Content = cellBorder,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            };
            ToolTip.SetTip(btn, $"{LunarCalendarEngine.GetVietnameseDayOfWeek(dt.DayOfWeek)}, {dt:dd/MM/yyyy} · ÂL {ld.Day}/{ld.MonthName}");
            btn.Click += (_, _) =>
            {
                _selectedDate = capturedDate.Date;
                _blocProverbExtraOffset = 0;
                if (capturedDate.Month != _displayedMonth.Month || capturedDate.Year != _displayedMonth.Year)
                {
                    _displayedMonth = new DateTime(capturedDate.Year, capturedDate.Month, 1);
                    BuildCalendarMonth();
                }
                _circleMiniMonth = new DateTime(capturedDate.Year, capturedDate.Month, 1);
                UpdateSelectedDayDetails(_selectedDate);
            };
            BlocWeekDaysGrid.Children.Add(btn);
        }
    }

    private void BlocProverbCard_PointerPressed(object? s, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _blocProverbExtraOffset = (_blocProverbExtraOffset + 1) % Math.Max(1, VietnameseProverbService.Count);
        UpdateBlocProverbText(_selectedDate, LunarCalendarEngine.GetLunarDate(_selectedDate));
        e.Handled = true;
    }

    private void CulturalToggleReminders_Click(object? s, RoutedEventArgs e)
    {
        bool opening = !CulturalReminderDrawer.IsVisible;
        CulturalReminderDrawer.IsVisible = opening;
        CulturalRemErrorText.IsVisible = false;
        if (opening)
        {
            ResetTimePickersToDefault();
            Dispatcher.UIThread.Post(() => CulturalRemTitleBox.Focus(), DispatcherPriority.Input);
        }
    }

    private void CulturalCloseReminders_Click(object? s, RoutedEventArgs e)
    {
        CulturalReminderDrawer.IsVisible = false;
        CulturalRemErrorText.IsVisible = false;
    }

    private void CulturalToggleCalType_Click(object? s, RoutedEventArgs e)
    {
        _newReminderCalendarType = _newReminderCalendarType == ReminderCalendarType.Solar
            ? ReminderCalendarType.Lunar
            : ReminderCalendarType.Solar;
        CulturalCalTypeBtn.Content = _newReminderCalendarType == ReminderCalendarType.Solar ? "Dương" : "Âm";
    }

    private void CulturalCycleRecurrence_Click(object? s, RoutedEventArgs e)
    {
        _newReminderRecurrence = _newReminderRecurrence switch
        {
            ReminderRecurrence.None => ReminderRecurrence.Monthly,
            ReminderRecurrence.Monthly => ReminderRecurrence.Yearly,
            _ => ReminderRecurrence.None
        };
        CulturalRecTypeBtn.Content = _newReminderRecurrence switch
        {
            ReminderRecurrence.Monthly => "Tháng",
            ReminderRecurrence.Yearly => "Năm",
            _ => "1 lần"
        };
    }

    private void CulturalRemInput_KeyDown(object? s, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CulturalSaveReminder_Click(s, new RoutedEventArgs());
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            CulturalCloseReminders_Click(s, new RoutedEventArgs());
            e.Handled = true;
        }
    }

    private void CulturalSaveReminder_Click(object? s, RoutedEventArgs e)
    {
        CulturalRemErrorText.IsVisible = false;
        string title = (CulturalRemTitleBox.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            CulturalRemErrorText.Text = "Vui lòng nhập nội dung nhắc việc.";
            CulturalRemErrorText.IsVisible = true;
            Dispatcher.UIThread.Post(() => CulturalRemTitleBox.Focus(), DispatcherPriority.Input);
            return;
        }

        string? timeText = ReadSelectedTime(CulturalHourCombo, CulturalMinuteCombo);
        SaveOrUpdateReminderCore(title, timeText);
        CulturalRemTitleBox.Text = string.Empty;
        CulturalSaveRemBtn.Content = "+ Lưu";
        CancelEditingState();
    }

    private void ExitApplication()
    {
        _isExiting = true;
        Close();
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
            d.Shutdown();
    }
}
