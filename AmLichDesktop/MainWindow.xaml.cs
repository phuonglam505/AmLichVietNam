using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using AmLichDesktop.Models;
using AmLichDesktop.Services;
using WpfApplication = System.Windows.Application;
using WpfBrush = System.Windows.Media.Brush;
using WpfButton = System.Windows.Controls.Button;
using WpfCheckBox = System.Windows.Controls.CheckBox;
using WpfCursors = System.Windows.Input.Cursors;
using WpfKey = System.Windows.Input.Key;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace AmLichDesktop;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly TrayService _trayService;
    private readonly ReminderService _reminderService;
    private readonly DispatcherTimer _midnightTimer;
    private readonly DispatcherTimer _weatherTimer;
    private readonly ObservableCollection<CalendarDayItem> _calendarDays = [];
    private readonly ObservableCollection<ReminderDisplayItem> _selectedDayReminders = [];

    private DateTime _currentToday;
    private DateTime _displayedMonth;
    private DateTime _selectedDate;
    private ReminderCalendarType _newReminderCalendarType = ReminderCalendarType.Solar;
    private ReminderRecurrence _newReminderRecurrence = ReminderRecurrence.None;
    private WeatherInfo? _lastWeather;
    private CancellationTokenSource? _weatherCts;
    private SettingsWindow? _settingsWindow;
    private DateLookupWindow? _dateLookupWindow;
    private readonly List<ReminderAlertWindow> _activeAlerts = [];
    private readonly List<DispatcherTimer> _snoozeTimers = [];
    private int _activeBackgroundIndex = 1;
    private int _loadedBackgroundIndex = -1;
    private double _currentOuterRadius = 22.0;
    private WidgetFrameStyle? _appliedClassicFrameStyle;
    private double _appliedClassicFrameRadius = -1;
    private bool _monthYearSelectorsInitialized;
    private int _idleTrimTickCounter;
    private bool _isAdjustingViewport;
    private bool _isAcrylicApplied;
    private bool _isExiting;
    private IntPtr _foregroundEventHook;
    private IntPtr _minimizeEndEventHook;
    private Win32Helper.WinEventDelegate? _foregroundEventCallback;
    private bool _suppressBottomForce;
    private string? _editingReminderId;
    private DesktopCelebrationOverlay? _celebrationOverlay;
    private string? _lastAutoCelebrationSlotKey;
    private DateTime _cachedTodayLunarDate = DateTime.MinValue;
    private LunarDate? _cachedTodayLunar;
    private string? _appliedShapeOverlayKey;
    private ReminderCalendarType _circleRemCalType = ReminderCalendarType.Solar;
    private ReminderRecurrence _circleRemRecurrence = ReminderRecurrence.None;
    private DateTime _circleMiniMonth;
    private string? _circleEditingReminderId;
    private ReminderCalendarType _culturalRemCalType = ReminderCalendarType.Solar;
    private ReminderRecurrence _culturalRemRecurrence = ReminderRecurrence.None;
    private string? _culturalEditingReminderId;
    private int _blocProverbExtraOffset;
    private bool _wasFestiveVisualActive;

    private static readonly System.Windows.Media.FontFamily FontModernFamily = new("Segoe UI");
    private static readonly System.Windows.Media.FontFamily FontSerifFamily = new("Cambria, Georgia, Times New Roman");
    private static readonly System.Windows.Media.FontFamily FontSleekFamily = new("Bahnschrift Light, Segoe UI Light, Segoe UI");

    private const string AllDayHourLabel = "--";
    private static readonly string[] ReminderHourPresets =
    [
        "07", "08", "09", "10", "11", "12", "13", "14", "15", "16", "17", "18",
        "19", "20", "21", "22", "23", "00", "01", "02", "03", "04", "05", "06",
        AllDayHourLabel
    ];
    private static readonly string[] ReminderMinutePresets =
    [
        "00", "05", "10", "15", "20", "25", "30", "35", "40", "45", "50", "55"
    ];

    public AppSettings CurrentSettings => _settings;
    public int ActiveBackgroundIndex => _activeBackgroundIndex;

    public MainWindow()
    {
        InitializeComponent();

        _settings = SettingsService.Load();
        _trayService = new TrayService();
        _reminderService = new ReminderService(customFolder: _settings.CustomRemindersFolder);
        _reminderService.ExternalChangeDetected += () => Dispatcher.Invoke(() =>
        {
            BuildCalendarMonth();
            UpdateSelectedDayDetails(_selectedDate);
        });
        _currentToday = DateTime.Today;
        _selectedDate = _currentToday;
        _displayedMonth = new DateTime(_currentToday.Year, _currentToday.Month, 1);
        _circleMiniMonth = _displayedMonth;

        CalendarDaysGrid.ItemsSource = _calendarDays;
        SelectedDayRemindersList.ItemsSource = _selectedDayReminders;
        CircleRemindersList.ItemsSource = _selectedDayReminders;
        CulturalRemindersList.ItemsSource = _selectedDayReminders;
        PopulateReminderTimeCombos();

        WireTrayEvents();

        // Single ultra-lightweight minute-aligned timer (wakes ONLY once per minute at :00.150 — 92% fewer CPU wakeups!)
        _midnightTimer = new DispatcherTimer();
        _midnightTimer.Tick += MidnightTimer_Tick;
        ScheduleNextMinuteTick();
        _midnightTimer.Start();

        // Auto-refresh weather every 30 minutes when Mode 3 is active
        _weatherTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMinutes(30)
        };
        _weatherTimer.Tick += async (_, _) => await RefreshWeatherAsync(forceResolveLocation: false);

        SourceInitialized += MainWindow_SourceInitialized;
        Loaded += MainWindow_Loaded;
        LocationChanged += (_, _) => UpdateAcrylicBackdropViewport();
        SizeChanged += MainWindow_SizeChanged;
        Closing += MainWindow_Closing;

        ApplySettingsToUi();
        InitializeActiveBackground();
        WeatherIconHost.Content = WeatherIconFactory.CreateIcon(2, isDay: true);
        CircleWeatherIconHost.Content = WeatherIconFactory.CreateIcon(2, isDay: true);
        BuildCalendarMonth();
        UpdateSelectedDayDetails(_selectedDate);
        UpdateLiveClock();
        UpdateReminderFormSelectors();
    }

    private void InitializeActiveBackground()
    {
        _activeBackgroundIndex = _settings.BackgroundMode == WidgetBackgroundMode.Fixed
            ? Math.Clamp(_settings.FixedBackgroundIndex, 1, BackgroundService.TotalCount)
            : BackgroundService.PickRandomIndex();
        ApplyBackgroundVisual();
    }

    private void ApplyBackgroundVisual(bool animateFade = false)
    {
        if (_settings.BackgroundMode == WidgetBackgroundMode.None)
        {
            WallpaperLayer.BeginAnimation(OpacityProperty, null);
            WallpaperLayer.Visibility = Visibility.Collapsed;
            WallpaperScrimLayer.Visibility = Visibility.Collapsed;
            WallpaperImageBrush.ImageSource = null;
            QuickShuffleBgButton.Visibility = Visibility.Collapsed;
            _loadedBackgroundIndex = -1;
            SetInnerCardsTransparency(hasWallpaper: false);
            return;
        }

        int targetIndex = _settings.BackgroundMode == WidgetBackgroundMode.Fixed
            ? Math.Clamp(_settings.FixedBackgroundIndex, 1, BackgroundService.TotalCount)
            : Math.Clamp(_activeBackgroundIndex, 1, BackgroundService.TotalCount);

        _activeBackgroundIndex = targetIndex;
        bool imageChanged = _loadedBackgroundIndex != targetIndex || WallpaperImageBrush.ImageSource is null;
        if (imageChanged)
        {
            var bmp = BackgroundService.LoadBitmap(targetIndex);
            if (bmp is null)
            {
                WallpaperLayer.BeginAnimation(OpacityProperty, null);
                WallpaperLayer.Visibility = Visibility.Collapsed;
                WallpaperScrimLayer.Visibility = Visibility.Collapsed;
                QuickShuffleBgButton.Visibility = Visibility.Collapsed;
                _loadedBackgroundIndex = -1;
                SetInnerCardsTransparency(hasWallpaper: false);
                return;
            }
            WallpaperImageBrush.ImageSource = bmp;
            _loadedBackgroundIndex = targetIndex;
        }

        double bgOpacity = Math.Clamp(_settings.BackgroundOpacity, 0.15, 0.85);
        double surfaceOpacity = Math.Clamp(_settings.Opacity, 0.0, 1.0);
        WallpaperScrimLayer.Opacity = Math.Clamp(0.75 - bgOpacity * 0.55, 0.20, 0.65) * surfaceOpacity;
        WallpaperLayer.Visibility = Visibility.Visible;
        WallpaperScrimLayer.Visibility = Visibility.Visible;
        QuickShuffleBgButton.Visibility = Visibility.Visible;

        if (animateFade && imageChanged)
        {
            WallpaperLayer.BeginAnimation(OpacityProperty, new DoubleAnimation
            {
                From = Math.Max(0.06, bgOpacity * 0.22),
                To = bgOpacity,
                Duration = TimeSpan.FromMilliseconds(240),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            });
        }
        else
        {
            WallpaperLayer.BeginAnimation(OpacityProperty, null);
            WallpaperLayer.Opacity = bgOpacity;
        }

        SetInnerCardsTransparency(hasWallpaper: true);
    }

    private void MainCard_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        AnimateHeaderActionsOpacity(1.0);
    }

    private void MainCard_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        AnimateHeaderActionsOpacity(0.48);
    }

    private void AnimateHeaderActionsOpacity(double toOpacity)
    {
        HeaderActionsPanel.BeginAnimation(OpacityProperty, new DoubleAnimation
        {
            To = toOpacity,
            Duration = TimeSpan.FromMilliseconds(180),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        });
    }

    private void QuickShuffleBg_Click(object sender, RoutedEventArgs e)
    {
        if (_settings.BackgroundMode == WidgetBackgroundMode.None) return;
        _activeBackgroundIndex = BackgroundService.PickRandomIndex(_activeBackgroundIndex);
        if (_settings.BackgroundMode == WidgetBackgroundMode.Fixed)
        {
            _settings.FixedBackgroundIndex = _activeBackgroundIndex;
            SettingsService.Save(_settings);
        }
        ApplyBackgroundVisual(animateFade: true);
        _settingsWindow?.SyncFromSettings(_settings);
    }

    private WpfBrush GetWidgetBrush(string key) =>
        (WpfBrush)(Resources.Contains(key) ? Resources[key] : WpfApplication.Current.Resources[key]);

    private void SetInnerCardsTransparency(bool hasWallpaper)
    {
        // All floating sub-cards already bind to SubCardBgBrush which ThemeService tunes
        // cleanly for both crisp solid/gradient mode and frosted-glass wallpaper mode.
        var headerBg = hasWallpaper
            ? GetWidgetBrush("HeaderBgBrush")
            : System.Windows.Media.Brushes.Transparent;
        DragHeaderBar.Background = headerBg;

        // Subtle readability boost when a detailed Vietnamese heritage photo is behind the cards,
        // when frosted glass (Acrylic) is active, OR when user lowers background opacity below 48%!
        bool isAcrylicGlass = _settings.EnableAcrylicBlur;
        bool isTransparentOnDesktop = !hasWallpaper && (_settings.Opacity < 0.48 || isAcrylicGlass);
        bool needTextHalo = hasWallpaper || isTransparentOnDesktop;

        FontWeight readableWeight = needTextHalo ? FontWeights.Bold : FontWeights.SemiBold;
        HeroSolarMonthYearText.FontWeight = readableWeight;
        HeroLunarMonthYearText.FontWeight = readableWeight;
        LiveClockSubLineText.FontWeight = needTextHalo ? FontWeights.SemiBold : FontWeights.Normal;

        if (needTextHalo)
        {
            bool isLightTheme = _settings.Theme is WidgetTheme.LightPaper or WidgetTheme.VanNienGreen or WidgetTheme.MistySky;
            var haloColor = isLightTheme
                ? System.Windows.Media.Color.FromArgb(isTransparentOnDesktop ? (byte)228 : (byte)200, 255, 255, 255)
                : System.Windows.Media.Color.FromArgb(isTransparentOnDesktop ? (byte)230 : (byte)200, 0, 0, 0);

            var haloFx = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = haloColor,
                BlurRadius = isTransparentOnDesktop ? 5.0 : 4.0,
                ShadowDepth = 0,
                Opacity = isTransparentOnDesktop ? 0.90 : 0.80
            };
            haloFx.Freeze();
            ContentRootPanel.Effect = haloFx;
            CircularMedallionView.Effect = haloFx;
            CulturalShapesHost.Effect = haloFx;
        }
        else
        {
            ContentRootPanel.Effect = null;
            CircularMedallionView.Effect = null;
            CulturalShapesHost.Effect = null;
        }
    }

    private void ApplyFrameStyle()
    {
        bool acrylicOn = _settings.EnableAcrylicBlur;
        double surfaceOpacity = Math.Clamp(_settings.Opacity, 0.0, 1.0);
        Border[] subCards = [HeroSectionCard, VanNienInfoStrip, ClockWeatherCard, MonthlyCalendarCard, RemindersSection, BlocLunarCard, BlocWeekStripCard, ScrollClockCard, MoonSplitCard, CulturalReminderDrawer];
        Border[] proverbCards = [MainProverbCard, BlocProverbCard, MoonProverbCard];

        InnerGlowLayer.Visibility = Visibility.Collapsed;

        // Default shadow color (black); GoldGlow overrides with warm amber aura
        MainCardShadow.Color = System.Windows.Media.Colors.Black;
        MainCardShadow.BlurRadius = 28;
        MainCardShadow.ShadowDepth = 8;

        bool isClassicOrnate = ClassicFrameFactory.IsClassicOrnate(_settings.FrameStyle);
        ContentRootPanel.Margin = isClassicOrnate ? new Thickness(6, 7, 6, 7) : new Thickness(0);

        double outerRadius;
        double subRadius;

        if (isClassicOrnate)
        {
            (double prefOuter, double prefSub, double borderThickness, bool useGoldBorder) = _settings.FrameStyle switch
            {
                WidgetFrameStyle.ClassicLongevity => (9.0, 7.0, 2.2, true),
                WidgetFrameStyle.ClassicLotus => (18.0, 12.0, 1.6, false),
                WidgetFrameStyle.ClassicDongSon => (10.0, 8.0, 2.0, false),
                WidgetFrameStyle.ClassicBamboo => (11.0, 9.0, 1.7, false),
                WidgetFrameStyle.ClassicImperial => (5.0, 5.0, 1.9, true),
                WidgetFrameStyle.ClassicCloud => (15.0, 11.0, 1.7, false),
                WidgetFrameStyle.ClassicCoin => (10.0, 8.0, 2.0, true),
                WidgetFrameStyle.ClassicApricot => (16.0, 11.0, 1.6, false),
                WidgetFrameStyle.ClassicScroll => (12.0, 9.0, 1.8, false),
                WidgetFrameStyle.ClassicLacquered => (8.0, 7.0, 2.1, true),
                _ => (12.0, 8.0, 1.8, false) // ClassicDouble
            };

            outerRadius = prefOuter;
            subRadius = prefSub;

            MainCardBgLayer.CornerRadius = new CornerRadius(outerRadius);
            MainCardBgLayer.BorderThickness = new Thickness(borderThickness);
            MainCardBgLayer.BorderBrush = useGoldBorder
                ? GetWidgetBrush("FrameMetallicBrush")
                : GetWidgetBrush("FrameMetallicBrush");

            // Reuse existing vector overlay when frame style & radius haven't changed (zero GC churn during slider drags!)
            if (_appliedClassicFrameStyle != _settings.FrameStyle || Math.Abs(_appliedClassicFrameRadius - outerRadius) > 0.1 || ClassicFrameHost.Content is null)
            {
                ClassicFrameHost.Content = ClassicFrameFactory.CreateOverlay(_settings.FrameStyle, outerRadius);
                _appliedClassicFrameStyle = _settings.FrameStyle;
                _appliedClassicFrameRadius = outerRadius;
            }
            ClassicFrameHost.Visibility = Visibility.Visible;

            foreach (var card in subCards)
            {
                card.CornerRadius = new CornerRadius(subRadius);
                card.BorderThickness = new Thickness(1);
                card.Background = GetWidgetBrush("SubCardBgBrush");
                card.BorderBrush = useGoldBorder
                    ? GetWidgetBrush("FrameSubtleBrush")
                    : GetWidgetBrush("SubCardBorderBrush");
            }
        }
        else
        {
            ClassicFrameHost.Visibility = Visibility.Collapsed;
            ClassicFrameHost.Content = null;
            _appliedClassicFrameStyle = null;
            _appliedClassicFrameRadius = -1;

            switch (_settings.FrameStyle)
            {
                case WidgetFrameStyle.Borderless:
                    outerRadius = 18;
                    subRadius = 12;
                    MainCardBgLayer.CornerRadius = new CornerRadius(outerRadius);
                    MainCardBgLayer.BorderThickness = new Thickness(0);
                    MainCardBgLayer.BorderBrush = System.Windows.Media.Brushes.Transparent;
                    foreach (var card in subCards)
                    {
                        card.CornerRadius = new CornerRadius(subRadius);
                        card.BorderThickness = new Thickness(0);
                        card.Background = System.Windows.Media.Brushes.Transparent;
                        card.BorderBrush = System.Windows.Media.Brushes.Transparent;
                    }
                    break;

                case WidgetFrameStyle.GoldGlow:
                    outerRadius = 20;
                    subRadius = 13;
                    MainCardBgLayer.CornerRadius = new CornerRadius(outerRadius);
                    MainCardBgLayer.BorderThickness = new Thickness(2.0);
                    MainCardBgLayer.BorderBrush = GetWidgetBrush("FrameMetallicBrush");
                    InnerGlowLayer.CornerRadius = new CornerRadius(Math.Max(4, outerRadius - 2));
                    InnerGlowLayer.Margin = new Thickness(2);
                    InnerGlowLayer.BorderThickness = new Thickness(0.8);
                    InnerGlowLayer.BorderBrush = GetWidgetBrush("FrameInnerGlowBrush");
                    InnerGlowLayer.Visibility = Visibility.Visible;
                    MainCardShadow.Color = ThemeService.GetFrameAuraColor(_settings.Theme);
                    MainCardShadow.BlurRadius = 26;
                    MainCardShadow.ShadowDepth = 2;
                    foreach (var card in subCards)
                    {
                        card.CornerRadius = new CornerRadius(subRadius);
                        card.BorderThickness = new Thickness(1);
                        card.Background = GetWidgetBrush("SubCardBgBrush");
                        card.BorderBrush = GetWidgetBrush("FrameSubtleBrush");
                    }
                    break;

                case WidgetFrameStyle.SharpMinimal:
                    outerRadius = 6;
                    subRadius = 5;
                    MainCardBgLayer.CornerRadius = new CornerRadius(outerRadius);
                    MainCardBgLayer.BorderThickness = new Thickness(1.4);
                    MainCardBgLayer.BorderBrush = GetWidgetBrush("WidgetBorderBrush");
                    foreach (var card in subCards)
                    {
                        card.CornerRadius = new CornerRadius(subRadius);
                        card.BorderThickness = new Thickness(1);
                        card.Background = GetWidgetBrush("SubCardBgBrush");
                        card.BorderBrush = GetWidgetBrush("SubCardBorderBrush");
                    }
                    break;

                case WidgetFrameStyle.ModernGlass:
                default:
                    outerRadius = 22;
                    subRadius = 14;
                    MainCardBgLayer.CornerRadius = new CornerRadius(outerRadius);
                    MainCardBgLayer.BorderThickness = new Thickness(1);
                    MainCardBgLayer.BorderBrush = GetWidgetBrush("WidgetBorderBrush");
                    InnerGlowLayer.CornerRadius = new CornerRadius(Math.Max(4, outerRadius - 1));
                    InnerGlowLayer.Margin = new Thickness(0);
                    InnerGlowLayer.BorderThickness = new Thickness(1);
                    InnerGlowLayer.BorderBrush = GetWidgetBrush("InnerGlowBrush");
                    InnerGlowLayer.Visibility = Visibility.Visible;
                    foreach (var card in subCards)
                    {
                        card.CornerRadius = new CornerRadius(subRadius);
                        card.BorderThickness = new Thickness(1);
                        card.Background = GetWidgetBrush("SubCardBgBrush");
                        card.BorderBrush = GetWidgetBrush("SubCardBorderBrush");
                    }
                    break;
            }
        }

        _currentOuterRadius = outerRadius;
        bool isBorderless = _settings.FrameStyle == WidgetFrameStyle.Borderless;
        foreach (var pCard in proverbCards)
        {
            pCard.CornerRadius = new CornerRadius(Math.Max(5, subRadius - 2));
            pCard.BorderThickness = new Thickness(isBorderless ? 0 : 0.9);
            pCard.BorderBrush = isBorderless ? System.Windows.Media.Brushes.Transparent : GetWidgetBrush("FrameSubtleBrush");
        }
        double innerLayerRadius = Math.Max(0, outerRadius - 1);
        WideFestiveBanner.CornerRadius = new CornerRadius(Math.Max(5, subRadius - 1));
        MainCard.CornerRadius = new CornerRadius(outerRadius);
        AcrylicBackdropLayer.CornerRadius = new CornerRadius(outerRadius);
        WallpaperLayer.CornerRadius = new CornerRadius(innerLayerRadius);
        WallpaperScrimLayer.CornerRadius = new CornerRadius(innerLayerRadius);
        DragHeaderBar.CornerRadius = new CornerRadius(innerLayerRadius, innerLayerRadius, 0, 0);

        double targetShadowOpacity = acrylicOn
            ? 0.0
            : (_settings.FrameStyle == WidgetFrameStyle.GoldGlow ? 0.42 : 0.38) * Math.Max(surfaceOpacity, _settings.FrameStyle == WidgetFrameStyle.GoldGlow ? 0.35 : 0.0);

        if (targetShadowOpacity <= 0.01)
        {
            MainCardBgLayer.Effect = null;
        }
        else
        {
            MainCardShadow.Opacity = targetShadowOpacity;
            if (!ReferenceEquals(MainCardBgLayer.Effect, MainCardShadow))
            {
                MainCardBgLayer.Effect = MainCardShadow;
            }
        }

        ApplyShapeStyle();
    }

    private static bool IsCulturalShape(WidgetShapeStyle shape) =>
        shape is WidgetShapeStyle.TearOffBloc or WidgetShapeStyle.VerticalScroll or WidgetShapeStyle.MoonPhase;

    private static bool ModeUsesWeather(WidgetDisplayMode mode, WidgetShapeStyle shape) =>
        shape == WidgetShapeStyle.CircularMedallion || IsCulturalShape(shape)
            ? mode != WidgetDisplayMode.ClockAndReminders
            : mode is WidgetDisplayMode.ClockRemindersAndWeather or WidgetDisplayMode.FullCalendar;

    private static bool ModeShowsClock(WidgetDisplayMode mode) =>
        mode is WidgetDisplayMode.ClockAndReminders or WidgetDisplayMode.ClockRemindersAndWeather or WidgetDisplayMode.FullCalendar;

    private void ConfigureBodyGrid(bool horizontal)
    {
        if (horizontal)
        {
            MainBodyCol0.Width = new GridLength(274);
            MainBodyCol1.Width = new GridLength(1, GridUnitType.Star);
            Grid.SetRow(HeroSectionCard, 0);
            Grid.SetColumn(HeroSectionCard, 0);
            Grid.SetColumnSpan(HeroSectionCard, 1);
            HeroSectionCard.Margin = new Thickness(10, 2, 5, 7);
            HeroSectionCard.VerticalAlignment = VerticalAlignment.Stretch;

            if (_settings.DisplayMode == WidgetDisplayMode.AuspiciousInfo)
            {
                // Hoàng đạo mode: VanNienInfoStrip sits right beside HeroSectionCard at matching height
                Grid.SetRow(VanNienInfoStrip, 0);
                Grid.SetColumn(VanNienInfoStrip, 1);
                Grid.SetColumnSpan(VanNienInfoStrip, 1);
                VanNienInfoStrip.Margin = new Thickness(5, 2, 10, 7);
                VanNienInfoStrip.VerticalAlignment = VerticalAlignment.Stretch;

                Grid.SetRow(ClockWeatherCard, 3);
                Grid.SetColumn(ClockWeatherCard, 0);
                Grid.SetColumnSpan(ClockWeatherCard, 2);
                ClockWeatherCard.VerticalAlignment = VerticalAlignment.Top;
            }
            else
            {
                // Gọn / Thời tiết / Đầy đủ: ClockWeatherCard sits beside HeroSectionCard at matching height
                Grid.SetRow(ClockWeatherCard, 0);
                Grid.SetColumn(ClockWeatherCard, 1);
                Grid.SetColumnSpan(ClockWeatherCard, 1);
                ClockWeatherCard.Margin = new Thickness(5, 2, 10, 7);
                ClockWeatherCard.VerticalAlignment = VerticalAlignment.Stretch;

                // In Đầy đủ mode, VanNienInfoStrip spans full width cleanly below the 2 top cards!
                Grid.SetRow(VanNienInfoStrip, 4);
                Grid.SetColumn(VanNienInfoStrip, 0);
                Grid.SetColumnSpan(VanNienInfoStrip, 2);
                VanNienInfoStrip.Margin = new Thickness(10, 0, 10, 7);
                VanNienInfoStrip.VerticalAlignment = VerticalAlignment.Top;
            }

            // HorizontalWide: place Daily Proverb cleanly full-width right ABOVE Reminders (Row 6 above Row 7)!
            Grid.SetRow(MainProverbCard, 6);
            Grid.SetColumn(MainProverbCard, 0);
            Grid.SetColumnSpan(MainProverbCard, 2);
            MainProverbCard.Margin = new Thickness(10, 0, 10, 7);
        }
        else
        {
            MainBodyCol0.Width = new GridLength(1, GridUnitType.Star);
            MainBodyCol1.Width = new GridLength(0);
            Grid.SetRow(HeroSectionCard, 0);
            Grid.SetColumn(HeroSectionCard, 0);
            Grid.SetColumnSpan(HeroSectionCard, 2);
            HeroSectionCard.Margin = new Thickness(10, 2, 10, 7);
            HeroSectionCard.VerticalAlignment = VerticalAlignment.Top;

            // Vertical & Octagon: place Daily Proverb right ABOVE Clock & Weather (Row 2 above Row 3)!
            Grid.SetRow(MainProverbCard, 2);
            Grid.SetColumn(MainProverbCard, 0);
            Grid.SetColumnSpan(MainProverbCard, 2);
            MainProverbCard.Margin = new Thickness(10, 0, 10, 7);

            Grid.SetRow(ClockWeatherCard, 3);
            Grid.SetColumn(ClockWeatherCard, 0);
            Grid.SetColumnSpan(ClockWeatherCard, 2);
            ClockWeatherCard.Margin = new Thickness(10, 0, 10, 7);
            ClockWeatherCard.VerticalAlignment = VerticalAlignment.Top;

            Grid.SetRow(VanNienInfoStrip, 4);
            Grid.SetColumn(VanNienInfoStrip, 0);
            Grid.SetColumnSpan(VanNienInfoStrip, 2);
            VanNienInfoStrip.Margin = new Thickness(10, 0, 10, 7);
            VanNienInfoStrip.VerticalAlignment = VerticalAlignment.Top;
        }
    }

    private void SetAutoHeightWindowWidth(double targetWidth)
    {
        if (!double.IsNaN(MainCard.Width)) MainCard.Width = double.NaN;
        if (!double.IsNaN(MainCard.Height)) MainCard.Height = double.NaN;
        if (SizeToContent != SizeToContent.Height) SizeToContent = SizeToContent.Height;
        if (double.IsNaN(Width) || Math.Abs(Width - targetWidth) > 0.5) Width = targetWidth;
    }

    private void ApplyShapeStyle()
    {
        bool isClassicOrnate = ClassicFrameFactory.IsClassicOrnate(_settings.FrameStyle);

        switch (_settings.ShapeStyle)
        {
            case WidgetShapeStyle.CircularMedallion:
                ContentRootPanel.Visibility = Visibility.Collapsed;
                CircularMedallionView.Visibility = Visibility.Visible;
                CulturalShapesHost.Visibility = Visibility.Collapsed;
                ClassicFrameHost.Visibility = Visibility.Collapsed;
                InnerGlowLayer.Visibility = Visibility.Collapsed;
                SpecularTopSheen.Visibility = Visibility.Collapsed;
                // Lock MainCard to 360x360 and use SizeToContent.WidthAndHeight so Small (88%) / Medium (100%) / Large (112%)
                // scale the circle, outer frame ring, clock dial & content 100% concentrically with ZERO clipping or offset!
                if (Math.Abs(MainCard.Width - 360) > 0.5) MainCard.Width = 360;
                if (Math.Abs(MainCard.Height - 360) > 0.5) MainCard.Height = 360;
                if (SizeToContent != SizeToContent.WidthAndHeight)
                {
                    Width = double.NaN;
                    Height = double.NaN;
                    SizeToContent = SizeToContent.WidthAndHeight;
                }
                var circleRadius = new CornerRadius(180);
                MainCard.CornerRadius = circleRadius;
                MainCardBgLayer.CornerRadius = circleRadius;
                MainCardBgLayer.BorderThickness = new Thickness(0);
                AcrylicBackdropLayer.CornerRadius = circleRadius;
                WallpaperLayer.CornerRadius = circleRadius;
                WallpaperScrimLayer.CornerRadius = circleRadius;
                break;

            case WidgetShapeStyle.TearOffBloc:
                ContentRootPanel.Visibility = Visibility.Collapsed;
                CircularMedallionView.Visibility = Visibility.Collapsed;
                CulturalShapesHost.Visibility = Visibility.Visible;
                TearOffBlocView.Visibility = Visibility.Visible;
                VerticalScrollView.Visibility = Visibility.Collapsed;
                ScrollBottomRoller.Visibility = Visibility.Collapsed;
                MoonPhaseView.Visibility = Visibility.Collapsed;
                SpecularTopSheen.Visibility = Visibility.Collapsed;
                SetAutoHeightWindowWidth(358);
                CulturalShapesHost.Margin = isClassicOrnate ? new Thickness(6, 7, 6, 7) : new Thickness(0);
                BlocTopSpine.CornerRadius = new CornerRadius(Math.Max(4, _currentOuterRadius - 1), Math.Max(4, _currentOuterRadius - 1), 0, 0);
                break;

            case WidgetShapeStyle.VerticalScroll:
                ContentRootPanel.Visibility = Visibility.Collapsed;
                CircularMedallionView.Visibility = Visibility.Collapsed;
                CulturalShapesHost.Visibility = Visibility.Visible;
                TearOffBlocView.Visibility = Visibility.Collapsed;
                VerticalScrollView.Visibility = Visibility.Visible;
                ScrollBottomRoller.Visibility = Visibility.Visible;
                MoonPhaseView.Visibility = Visibility.Collapsed;
                SpecularTopSheen.Visibility = Visibility.Visible;
                SetAutoHeightWindowWidth(228);
                CulturalShapesHost.Margin = isClassicOrnate ? new Thickness(5, 6, 5, 6) : new Thickness(0);
                break;

            case WidgetShapeStyle.MoonPhase:
                ContentRootPanel.Visibility = Visibility.Collapsed;
                CircularMedallionView.Visibility = Visibility.Collapsed;
                CulturalShapesHost.Visibility = Visibility.Visible;
                TearOffBlocView.Visibility = Visibility.Collapsed;
                VerticalScrollView.Visibility = Visibility.Collapsed;
                ScrollBottomRoller.Visibility = Visibility.Collapsed;
                MoonPhaseView.Visibility = Visibility.Visible;
                SpecularTopSheen.Visibility = Visibility.Visible;
                SetAutoHeightWindowWidth(374);
                CulturalShapesHost.Margin = isClassicOrnate ? new Thickness(6, 7, 6, 7) : new Thickness(0);
                break;

            case WidgetShapeStyle.OctagonChamfer:
                ContentRootPanel.Visibility = Visibility.Visible;
                CircularMedallionView.Visibility = Visibility.Collapsed;
                CulturalShapesHost.Visibility = Visibility.Collapsed;
                ClassicFrameHost.Visibility = Visibility.Collapsed;
                InnerGlowLayer.Visibility = Visibility.Collapsed;
                SpecularTopSheen.Visibility = Visibility.Collapsed;
                HeroSpecularLine.Visibility = Visibility.Visible;
                SetAutoHeightWindowWidth(408);
                ConfigureBodyGrid(horizontal: false);
                ContentRootPanel.Margin = new Thickness(8, 12, 8, 12);
                DragHeaderBar.Padding = new Thickness(24, 6, 22, 5);
                HeroInnerStackPanel.Margin = new Thickness(6, 7, 6, 10);
                HeroBadgesRow.Margin = new Thickness(4, 0, 4, 5);
                var zeroR = new CornerRadius(0);
                MainCard.CornerRadius = zeroR;
                MainCardBgLayer.CornerRadius = zeroR;
                MainCardBgLayer.BorderThickness = new Thickness(0);
                AcrylicBackdropLayer.CornerRadius = zeroR;
                WallpaperLayer.CornerRadius = zeroR;
                WallpaperScrimLayer.CornerRadius = zeroR;
                break;

            case WidgetShapeStyle.HorizontalWide:
                ContentRootPanel.Visibility = Visibility.Visible;
                CircularMedallionView.Visibility = Visibility.Collapsed;
                CulturalShapesHost.Visibility = Visibility.Collapsed;
                SpecularTopSheen.Visibility = Visibility.Visible;
                HeroSpecularLine.Visibility = Visibility.Visible;
                SetAutoHeightWindowWidth(632);
                ConfigureBodyGrid(horizontal: true);
                ContentRootPanel.Margin = isClassicOrnate ? new Thickness(6, 7, 6, 7) : new Thickness(0);
                DragHeaderBar.Padding = new Thickness(13, 9, 11, 6);
                HeroInnerStackPanel.Margin = new Thickness(6, 7, 6, 10);
                HeroBadgesRow.Margin = new Thickness(4, 0, 4, 5);
                break;

            case WidgetShapeStyle.ArchDome:
            case WidgetShapeStyle.Rectangle:
            default:
                ContentRootPanel.Visibility = Visibility.Visible;
                CircularMedallionView.Visibility = Visibility.Collapsed;
                CulturalShapesHost.Visibility = Visibility.Collapsed;
                SpecularTopSheen.Visibility = Visibility.Visible;
                HeroSpecularLine.Visibility = Visibility.Visible;
                SetAutoHeightWindowWidth(396);
                ConfigureBodyGrid(horizontal: false);
                ContentRootPanel.Margin = isClassicOrnate ? new Thickness(6, 7, 6, 7) : new Thickness(0);
                DragHeaderBar.Padding = new Thickness(13, 9, 11, 6);
                HeroInnerStackPanel.Margin = new Thickness(6, 7, 6, 10);
                HeroBadgesRow.Margin = new Thickness(4, 0, 4, 5);
                break;
        }

        UpdateShapeGeometryOverlay();
    }

    private void UpdateShapeGeometryOverlay()
    {
        double w = MainCard.ActualWidth > 10 ? MainCard.ActualWidth : Math.Max(100, Width - 28);
        double h = MainCard.ActualHeight > 10 ? MainCard.ActualHeight : (_settings.ShapeStyle == WidgetShapeStyle.CircularMedallion ? 360 : 360);

        string overlayKey = $"{_settings.ShapeStyle}|{_settings.FrameStyle}|{_settings.Theme}|{(int)Math.Round(w)}x{(int)Math.Round(h)}";
        if (string.Equals(_appliedShapeOverlayKey, overlayKey, StringComparison.Ordinal))
        {
            return;
        }
        _appliedShapeOverlayKey = overlayKey;
        ShapeFrameOverlayCanvas.Children.Clear();

        if (_settings.ShapeStyle == WidgetShapeStyle.CircularMedallion)
        {
            const double diameter = 360.0;
            const double r = diameter / 2.0;
            var clipGeo = new EllipseGeometry(new System.Windows.Point(r, r), r, r);
            clipGeo.Freeze();
            MainCardVisualHost.Clip = clipGeo;

            var overlay = ClassicFrameFactory.CreateCircularOrnamentsOverlay(
                _settings.FrameStyle,
                diameter,
                GetWidgetBrush("FrameMetallicBrush"),
                GetWidgetBrush("FrameSubtleBrush"),
                GetWidgetBrush("WidgetBorderBrush"),
                GetWidgetBrush("FrameInnerGlowBrush"));
            if (overlay is not null)
            {
                ShapeFrameOverlayCanvas.Children.Add(overlay);
                ShapeFrameOverlayCanvas.Visibility = Visibility.Visible;
            }
            else
            {
                ShapeFrameOverlayCanvas.Visibility = Visibility.Collapsed;
            }
            return;
        }

        if (_settings.ShapeStyle == WidgetShapeStyle.OctagonChamfer)
        {
            const double c = 28.0;
            MainCardVisualHost.Clip = ClassicFrameFactory.BuildOctagonGeometry(0, 0, w, h, c);

            var overlay = ClassicFrameFactory.CreateOctagonOrnamentsOverlay(
                _settings.FrameStyle,
                w,
                h,
                c,
                GetWidgetBrush("FrameMetallicBrush"),
                GetWidgetBrush("FrameSubtleBrush"),
                GetWidgetBrush("WidgetBorderBrush"),
                GetWidgetBrush("FrameInnerGlowBrush"));
            if (overlay is not null)
            {
                ShapeFrameOverlayCanvas.Children.Add(overlay);
                ShapeFrameOverlayCanvas.Visibility = Visibility.Visible;
            }
            else
            {
                ShapeFrameOverlayCanvas.Visibility = Visibility.Collapsed;
            }
            return;
        }

        MainCardVisualHost.Clip = null;
        ShapeFrameOverlayCanvas.Visibility = Visibility.Collapsed;
    }

    private void PopulateReminderTimeCombos()
    {
        ReminderHourCombo.ItemsSource = ReminderHourPresets;
        ReminderMinuteCombo.ItemsSource = ReminderMinutePresets;
        CircleRemHourCombo.ItemsSource = ReminderHourPresets;
        CircleRemMinuteCombo.ItemsSource = ReminderMinutePresets;
        CulturalRemHourCombo.ItemsSource = ReminderHourPresets;
        CulturalRemMinuteCombo.ItemsSource = ReminderMinutePresets;
        ResetMainReminderTimeToDefault();
        ResetCircleReminderTimeToDefault();
        ResetCulturalReminderTimeToDefault();
    }

    private void ResetCulturalReminderTimeToDefault()
    {
        CulturalRemHourCombo.SelectedIndex = 0;   // Default 07 giờ
        CulturalRemMinuteCombo.SelectedIndex = 0; // Default 00 phút
    }

    private void ResetMainReminderTimeToDefault()
    {
        ReminderHourCombo.SelectedIndex = 0;   // Default 07 giờ
        ReminderMinuteCombo.SelectedIndex = 0; // Default 00 phút
    }

    private void ResetCircleReminderTimeToDefault()
    {
        CircleRemHourCombo.SelectedIndex = 0;   // Default 07 giờ
        CircleRemMinuteCombo.SelectedIndex = 0; // Default 00 phút
    }

    private static bool TryReadHourMinuteCombos(
        System.Windows.Controls.ComboBox hourCombo,
        System.Windows.Controls.ComboBox minuteCombo,
        out string? formattedTime)
    {
        string hRaw = (hourCombo.Text ?? string.Empty).Trim();
        string mRaw = (minuteCombo.Text ?? string.Empty).Trim();

        if (string.IsNullOrEmpty(hRaw) || hRaw == AllDayHourLabel)
        {
            formattedTime = null;
            return true;
        }

        if (int.TryParse(hRaw, out int h) && h is >= 0 and <= 23)
        {
            int m = 0;
            if (!string.IsNullOrEmpty(mRaw) && mRaw != AllDayHourLabel)
            {
                if (!int.TryParse(mRaw, out m) || m is < 0 or > 59)
                {
                    formattedTime = null;
                    return false;
                }
            }
            formattedTime = $"{h:00}:{m:00}";
            return true;
        }

        formattedTime = null;
        return false;
    }

    private void ApplyFontStyle()
    {
        System.Windows.Media.FontFamily activeFamily = _settings.FontStyle switch
        {
            WidgetFontStyle.ClassicSerif => FontSerifFamily,
            WidgetFontStyle.SleekLight => FontSleekFamily,
            _ => FontModernFamily
        };

        // Synchronize chosen font consistently across the ENTIRE application window, Settings & Lookup windows!
        FontFamily = activeFamily;
        if (_settingsWindow is not null)
        {
            _settingsWindow.FontFamily = activeFamily;
        }
        if (_dateLookupWindow is not null)
        {
            _dateLookupWindow.FontFamily = activeFamily;
        }

        FontWeight numWeight = _settings.FontStyle == WidgetFontStyle.SleekLight ? FontWeights.Light : FontWeights.Bold;
        TextBlock[] numericDisplays =
        [
            HeroSolarDayText, HeroLunarDayText, CircleSolarDayText, CircleLunarDayText,
            LiveClockTimeText, CircleClockText,
            BlocSolarDayText, BlocLunarDayText, BlocClockText,
            ScrollSolarDayText, ScrollLunarDayText, ScrollClockText,
            MoonSolarDayText, MoonLunarDayText, MoonClockText
        ];
        foreach (var tb in numericDisplays)
        {
            tb.FontFamily = activeFamily;
            tb.FontWeight = numWeight;
        }
        WidgetTitleText.FontFamily = activeFamily;
        HeroSolarDayText.FontSize = _settings.FontStyle == WidgetFontStyle.SleekLight ? 48 : 46;
        HeroLunarDayText.FontSize = _settings.FontStyle == WidgetFontStyle.SleekLight ? 48 : 46;
        LiveClockTimeText.FontSize = _settings.FontStyle == WidgetFontStyle.SleekLight ? 24.5 : 23;
    }

    private void ApplyAcrylicBlur()
    {
        bool shouldEnable = _settings.EnableAcrylicBlur;
        _isAcrylicApplied = shouldEnable;

        if (!shouldEnable)
        {
            AcrylicBackdropLayer.Visibility = Visibility.Collapsed;
            AcrylicBackdropBrush.ImageSource = null;
            DesktopBackdropService.InvalidateCache();
            return;
        }

        var screen = GetCurrentScreen();
        var blurred = DesktopBackdropService.GetBlurredDesktopWallpaper(screen.Bounds.Width, screen.Bounds.Height);
        if (blurred is null)
        {
            AcrylicBackdropLayer.Visibility = Visibility.Collapsed;
            return;
        }

        AcrylicBackdropBrush.ImageSource = blurred;
        AcrylicBackdropLayer.CornerRadius = MainCardBgLayer.CornerRadius;
        AcrylicBackdropLayer.Visibility = Visibility.Visible;
        UpdateAcrylicBackdropViewport();
    }

    private System.Windows.Forms.Screen GetCurrentScreen()
    {
        double w = ActualWidth > 0 ? ActualWidth : (!double.IsNaN(Width) ? Width : 388.0);
        double h = ActualHeight > 0 ? ActualHeight : 420;
        double cx = Left + w / 2.0;
        double cy = Top + h / 2.0;

        foreach (var screen in System.Windows.Forms.Screen.AllScreens)
        {
            Rect bounds = Win32Helper.GetBoundsDip(this, screen);
            if (bounds.Contains(new System.Windows.Point(cx, cy)))
            {
                return screen;
            }
        }
        return System.Windows.Forms.Screen.PrimaryScreen ?? System.Windows.Forms.Screen.AllScreens[0];
    }

    private void UpdateAcrylicBackdropViewport()
    {
        if (!_isAcrylicApplied || AcrylicBackdropLayer.Visibility != Visibility.Visible || !IsLoaded)
        {
            return;
        }

        double scaleX = WidgetScaleTransform.ScaleX > 0.1 ? WidgetScaleTransform.ScaleX : 1.0;
        double scaleY = WidgetScaleTransform.ScaleY > 0.1 ? WidgetScaleTransform.ScaleY : 1.0;
        double cardW = MainCard.ActualWidth * scaleX;
        double cardH = MainCard.ActualHeight * scaleY;
        if (cardW <= 1 || cardH <= 1) return;

        var screen = GetCurrentScreen();
        Rect screenBounds = Win32Helper.GetBoundsDip(this, screen);
        if (screenBounds.Width <= 1 || screenBounds.Height <= 1) return;

        double cardLeft = Left + RootScaleHost.Margin.Left * scaleX;
        double cardTop = Top + RootScaleHost.Margin.Top * scaleY;

        double vx = (cardLeft - screenBounds.Left) / screenBounds.Width;
        double vy = (cardTop - screenBounds.Top) / screenBounds.Height;
        double vw = cardW / screenBounds.Width;
        double vh = cardH / screenBounds.Height;

        vx = Math.Clamp(vx, 0.0, Math.Max(0.0, 1.0 - vw));
        vy = Math.Clamp(vy, 0.0, Math.Max(0.0, 1.0 - vh));
        vw = Math.Clamp(vw, 0.01, 1.0);
        vh = Math.Clamp(vh, 0.01, 1.0);

        AcrylicBackdropBrush.Viewbox = new Rect(vx, vy, vw, vh);
    }

    private void EnsureMonthYearSelectorsInitialized()
    {
        if (_monthYearSelectorsInitialized) return;
        _monthYearSelectorsInitialized = true;
        for (int m = 1; m <= 12; m++)
        {
            MonthSelectCombo.Items.Add($"Thg {m}");
        }
        for (int y = 1950; y <= 2099; y++)
        {
            YearSelectCombo.Items.Add(y);
        }
        SyncMonthYearCombos();
    }

    private void SyncMonthYearCombos()
    {
        if (!_monthYearSelectorsInitialized) return;
        MonthSelectCombo.SelectedIndex = _displayedMonth.Month - 1;
        YearSelectCombo.SelectedItem = _displayedMonth.Year;
    }

    private void WireTrayEvents()
    {
        _trayService.ToggleVisibilityRequested += () => Dispatcher.Invoke(ToggleWidgetVisibility);
        _trayService.OpenSettingsRequested += () => Dispatcher.Invoke(OpenSettingsWindow);
        _trayService.OpenDateLookupRequested += () => Dispatcher.Invoke(OpenDateLookupWindow);
        _trayService.JumpToTodayRequested += () => Dispatcher.Invoke(() =>
        {
            if (!IsVisible) ShowWidget();
            JumpToToday();
        });
        _trayService.DisplayModeRequested += mode => Dispatcher.Invoke(() => SetDisplayMode(mode));
        _trayService.ToggleLockRequested += () => Dispatcher.Invoke(ToggleLockPosition);
        _trayService.ToggleWin11WidgetOnlyRequested += () => Dispatcher.Invoke(() => SetWin11WidgetOnlyMode(!_settings.Win11WidgetOnlyMode));
        _trayService.ToggleDoNotDisturbRequested += () => Dispatcher.Invoke(ToggleDoNotDisturb);
        _trayService.LayerModeRequested += mode => Dispatcher.Invoke(() => SetLayerMode(mode));
        _trayService.ThemeRequested += theme => Dispatcher.Invoke(() => SetTheme(theme));
        _trayService.OpacityRequested += opacity => Dispatcher.Invoke(() => SetOpacity(opacity));
        _trayService.ToggleStartupRequested += () => Dispatcher.Invoke(() =>
        {
            SetStartup(!_settings.StartWithWindows);
        });
        _trayService.CreateDesktopShortcutRequested += () => Dispatcher.Invoke(() =>
        {
            var (success, message) = ShortcutService.CreateDesktopShortcut();
            if (success)
            {
                _trayService.ShowReminderNotification("Âm Lịch Desktop", message);
            }
            else
            {
                System.Windows.MessageBox.Show(message, "Âm Lịch Desktop", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        });
        _trayService.TriggerCelebrationRequested += mode => Dispatcher.Invoke(() => TriggerDesktopCelebration(mode, 18.0));
        _trayService.StopCelebrationRequested += () => Dispatcher.Invoke(() => StopDesktopCelebration(smooth: true));
        _trayService.CheckForUpdatesRequested += () => Dispatcher.Invoke(() => _ = CheckForUpdatesAsync(manualTrigger: true));
        _trayService.ResetPositionRequested += () => Dispatcher.Invoke(() =>
        {
            if (!IsVisible) ShowWidget();
            ResetToDefaultPosition();
        });
        _trayService.ExitRequested += () => Dispatcher.Invoke(ExitApplication);
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        Win32Helper.HideFromAltTab(this);

        if (PresentationSource.FromVisual(this) is HwndSource source)
        {
            source.AddHook(WndProc);
        }

        InstallDesktopForegroundHook();
        Microsoft.Win32.SystemEvents.TimeChanged += SystemEvents_TimeOrPowerChanged;
        Microsoft.Win32.SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
        Activated += MainWindow_ActivatedOrDeactivated;
        Deactivated += MainWindow_ActivatedOrDeactivated;
        ApplyLayerMode();
        ApplyAcrylicBlur();
    }

    private void SystemEvents_DisplaySettingsChanged(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (IsVisible && !_isSettingsPreviewActive && IsDesktopBottomModeActive())
            {
                EnsurePinnedUnderOtherWindows();
            }
        });
    }

    private void MainWindow_ActivatedOrDeactivated(object? sender, EventArgs e)
    {
        if (!IsVisible || _isSettingsPreviewActive || !IsDesktopBottomModeActive()) return;
        Dispatcher.BeginInvoke(EnsurePinnedUnderOtherWindows);
    }

    private bool IsDesktopBottomModeActive() =>
        _settings.Win11WidgetOnlyMode || _settings.LayerMode == WidgetLayerMode.DesktopBottom;

    private void SystemEvents_TimeOrPowerChanged(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            _trayService.UpdateCalendarIcon(DateTime.Today, LunarCalendarEngine.GetLunarDate(DateTime.Today));
            MidnightTimer_Tick(this, EventArgs.Empty);
            if (IsVisible && !_isSettingsPreviewActive && IsDesktopBottomModeActive())
            {
                EnsurePinnedUnderOtherWindows();
            }
        });
    }

    private void SystemEvents_PowerModeChanged(object? sender, Microsoft.Win32.PowerModeChangedEventArgs e)
    {
        if (e.Mode == Microsoft.Win32.PowerModes.Resume)
        {
            SystemEvents_TimeOrPowerChanged(sender, EventArgs.Empty);
        }
    }

    private void InstallDesktopForegroundHook()
    {
        if (_foregroundEventHook != IntPtr.Zero) return;
        _foregroundEventCallback = OnForegroundWindowChanged;
        _foregroundEventHook = Win32Helper.SetWinEventHook(
            Win32Helper.EventSystemForeground,
            Win32Helper.EventSystemForeground,
            IntPtr.Zero,
            _foregroundEventCallback,
            0,
            0,
            Win32Helper.WinEventOutOfContext);
        _minimizeEndEventHook = Win32Helper.SetWinEventHook(
            Win32Helper.EventSystemMinimizeEnd,
            Win32Helper.EventSystemMinimizeEnd,
            IntPtr.Zero,
            _foregroundEventCallback,
            0,
            0,
            Win32Helper.WinEventOutOfContext);
    }

    private UpdatePromptWindow? _updatePromptWindow;
    private DateTime _lastAutoUpdateCheckUtc = DateTime.MinValue;

    private bool _isSettingsPreviewActive;

    private void OnForegroundWindowChanged(
        IntPtr hWinEventHook,
        uint eventType,
        IntPtr hwnd,
        int idObject,
        int idChild,
        uint dwEventThread,
        uint dwmsEventTime)
    {
        if (!IsVisible || hwnd == IntPtr.Zero || _isSettingsPreviewActive) return;
        if (!IsDesktopBottomModeActive()) return;

        if (_settingsWindow is not null && hwnd == new WindowInteropHelper(_settingsWindow).Handle) return;

        EnsurePinnedUnderOtherWindows();

        // Re-verify once after capture overlays (e.g. Zalo Ctrl+Shift+S) or Win+D animations finish (~180ms).
        // O(1) no-op when already strictly beneath all open applications; NEVER calls HWND_TOP or HWND_NOTOPMOST.
        _ = Task.Delay(180).ContinueWith(_ => Dispatcher.BeginInvoke(() =>
        {
            if (IsVisible && !_isSettingsPreviewActive && IsDesktopBottomModeActive())
            {
                EnsurePinnedUnderOtherWindows();
            }
        }));
    }

    private void EnsurePinnedUnderOtherWindows()
    {
        if (!IsVisible || _isSettingsPreviewActive || !IsDesktopBottomModeActive()) return;

        _suppressBottomForce = true;
        try
        {
            if (Topmost)
            {
                Topmost = false;
            }

            if (_settings.Win11WidgetOnlyMode)
            {
                if (WindowState == WindowState.Minimized)
                {
                    WindowState = WindowState.Normal;
                }
                Win32Helper.PlaceDirectlyAboveDesktop(this);
            }
            else
            {
                Win32Helper.SendToDesktopBottom(this);
            }
        }
        finally
        {
            _suppressBottomForce = false;
        }
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        RestoreWindowPosition();
        ApplySmallScreenFit();
        ApplyLayerMode();
        ApplyAcrylicBlur();
        MenuDoNotDisturbItem.IsChecked = _settings.DoNotDisturbMode;
        _trayService.SyncState(_settings, IsVisible);
        CheckDueReminders();

        if (ModeUsesWeather(_settings.DisplayMode, _settings.ShapeStyle))
        {
            _ = RefreshWeatherAsync(forceResolveLocation: false);
        }

        // Trigger full-screen holiday effect only during culturally appropriate hours (Tết, 30/4, 2/9, Trung Thu, Giáng Sinh)
        CheckAutoCelebrationSchedule();

        // Silent background update check 15 seconds after launch (zero startup slowdown)
        if (_settings.AutoCheckUpdates)
        {
            _ = Task.Delay(15000).ContinueWith(_ => Dispatcher.BeginInvoke(() => _ = CheckForUpdatesAsync(manualTrigger: false)));
        }

        // Trim one-time startup XAML/JIT working-set pages once UI has settled
        _ = Task.Delay(2500).ContinueWith(_ => Dispatcher.BeginInvoke(Win32Helper.TrimWorkingSet));

        // When auto-launched at Windows logon, Explorer's Progman/WorkerW shell may finish initializing
        // a couple of seconds after logon; re-apply desktop layer once to ensure widget stays visible!
        if (_settings.Win11WidgetOnlyMode || _settings.LayerMode == WidgetLayerMode.DesktopBottom)
        {
            _ = Task.Delay(3200).ContinueWith(_ => Dispatcher.BeginInvoke(() =>
            {
                if (IsVisible && !_isSettingsPreviewActive) ApplyLayerMode();
            }));
        }
    }

    private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!IsLoaded || _isAdjustingViewport) return;
        ApplySmallScreenFit();
        UpdateShapeGeometryOverlay();
        UpdateAcrylicBackdropViewport();
    }

    private Rect GetCurrentScreenWorkArea()
    {
        double w = ActualWidth > 0 ? ActualWidth : (!double.IsNaN(Width) ? Width : 388.0);
        double h = ActualHeight > 0 ? ActualHeight : 420;
        double cx = Left + w / 2.0;
        double cy = Top + h / 2.0;

        foreach (var screen in System.Windows.Forms.Screen.AllScreens)
        {
            Rect wa = Win32Helper.GetWorkAreaDip(this, screen);
            if (wa.Contains(new System.Windows.Point(cx, cy)))
            {
                return wa;
            }
        }
        return SystemParameters.WorkArea;
    }

    /// <summary>
    /// Ensures the calendar widget fits cleanly on smaller screens (e.g. 1366x768 or 1080p at 150% DPI)
    /// without ever disappearing below the Windows Taskbar.
    /// </summary>
    private void ApplySmallScreenFit()
    {
        if (_isAdjustingViewport) return;
        _isAdjustingViewport = true;
        try
        {
            Rect wa = GetCurrentScreenWorkArea();
            double preferredScale = _settings.SizeScale switch
            {
                WidgetSizeScale.Small => 0.88,
                WidgetSizeScale.Large => 1.12,
                _ => 1.0
            };

            double currentScaleY = WidgetScaleTransform.ScaleY;
            double currentScaleX = WidgetScaleTransform.ScaleX;
            double fallbackW = _settings.ShapeStyle == WidgetShapeStyle.CircularMedallion ? 388.0 : (double.IsNaN(Width) ? 396.0 : Width);
            double unscaledHeight = currentScaleY > 0.1 && ActualHeight > 0 ? ActualHeight / currentScaleY : ActualHeight;
            double unscaledWidth = currentScaleX > 0.1 && ActualWidth > 0 ? ActualWidth / currentScaleX : fallbackW;
            double maxAllowedHeight = Math.Max(360, wa.Height - 8);
            double maxAllowedWidth = Math.Max(320, wa.Width - 12);

            double fitCapY = unscaledHeight > 0 && unscaledHeight * preferredScale > maxAllowedHeight
                ? Math.Clamp(maxAllowedHeight / unscaledHeight, 0.78, preferredScale)
                : preferredScale;
            double fitCapX = unscaledWidth > 0 && unscaledWidth * preferredScale > maxAllowedWidth
                ? Math.Clamp(maxAllowedWidth / unscaledWidth, 0.78, preferredScale)
                : preferredScale;
            double targetScale = Math.Min(fitCapY, fitCapX);

            if (Math.Abs(WidgetScaleTransform.ScaleX - targetScale) > 0.01)
            {
                WidgetScaleTransform.ScaleX = targetScale;
                WidgetScaleTransform.ScaleY = targetScale;
                UpdateLayout();
            }

            // Keep widget bottom above the taskbar and top inside work area
            double renderedHeight = ActualHeight;
            if (renderedHeight > 0 && Top + renderedHeight > wa.Bottom)
            {
                Top = Math.Max(wa.Top, wa.Bottom - renderedHeight);
            }
            if (Top < wa.Top)
            {
                Top = wa.Top;
            }
        }
        finally
        {
            _isAdjustingViewport = false;
        }
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_isExiting)
        {
            e.Cancel = true;
            Hide();
            _trayService.SyncState(_settings, isVisible: false);
            return;
        }

        _midnightTimer.Stop();
        _weatherTimer.Stop();
        _weatherCts?.Cancel();
        _weatherCts?.Dispose();
        Microsoft.Win32.SystemEvents.TimeChanged -= SystemEvents_TimeOrPowerChanged;
        Microsoft.Win32.SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
        Activated -= MainWindow_ActivatedOrDeactivated;
        Deactivated -= MainWindow_ActivatedOrDeactivated;
        if (_foregroundEventHook != IntPtr.Zero)
        {
            Win32Helper.UnhookWinEvent(_foregroundEventHook);
            _foregroundEventHook = IntPtr.Zero;
        }
        if (_minimizeEndEventHook != IntPtr.Zero)
        {
            Win32Helper.UnhookWinEvent(_minimizeEndEventHook);
            _minimizeEndEventHook = IntPtr.Zero;
        }
        _settingsWindow?.Close();
        _dateLookupWindow?.Close();
        foreach (var st in _snoozeTimers) st.Stop();
        _snoozeTimers.Clear();
        StopDesktopCelebration();
        foreach (var alert in _activeAlerts.ToList())
        {
            alert.ForceClose();
        }
        _activeAlerts.Clear();
        _reminderService.Dispose();
        SaveWindowPosition();
        _trayService.Dispose();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32Helper.WmSysCommand &&
            _settings.Win11WidgetOnlyMode &&
            (wParam.ToInt32() & 0xFFF0) == Win32Helper.ScMinimize)
        {
            handled = true;
            return IntPtr.Zero;
        }

        if (msg == Win32Helper.WmWindowPosChanging &&
            IsDesktopBottomModeActive() &&
            !_suppressBottomForce &&
            !_isSettingsPreviewActive)
        {
            Win32Helper.ForceBottomInWindowPosChanging(hwnd, lParam, _settings.Win11WidgetOnlyMode);
        }
        else if (msg == Win32Helper.WmSettingChange && wParam.ToInt32() == Win32Helper.SpiSetDeskWallpaper)
        {
            DesktopBackdropService.InvalidateCache();
            if (_isAcrylicApplied)
            {
                Dispatcher.BeginInvoke(ApplyAcrylicBlur);
            }
        }
        return IntPtr.Zero;
    }

    private LunarDate GetCachedTodayLunar()
    {
        DateTime today = DateTime.Today;
        if (_cachedTodayLunar is null || _cachedTodayLunarDate != today)
        {
            _cachedTodayLunarDate = today;
            _cachedTodayLunar = LunarCalendarEngine.GetLunarDate(today);
        }
        return _cachedTodayLunar;
    }

    private void ScheduleNextMinuteTick()
    {
        DateTime now = DateTime.Now;
        int msUntilNextMinute = (60 - now.Second) * 1000 - now.Millisecond + 180;
        if (msUntilNextMinute < 500) msUntilNextMinute += 60_000;
        _midnightTimer.Interval = TimeSpan.FromMilliseconds(msUntilNextMinute);
    }

    private void MidnightTimer_Tick(object? sender, EventArgs e)
    {
        ScheduleNextMinuteTick();

        if (DateTime.Today != _currentToday)
        {
            if (_settings.AutoCheckUpdates && (DateTime.UtcNow - _lastAutoUpdateCheckUtc).TotalHours >= 20)
            {
                _ = CheckForUpdatesAsync(manualTrigger: false);
            }
            bool wasOnOldToday = _selectedDate.Date == _currentToday.Date;
            _currentToday = DateTime.Today;
            LunarDate todayLunar = GetCachedTodayLunar();

            if (wasOnOldToday)
            {
                _selectedDate = _currentToday;
                _displayedMonth = new DateTime(_currentToday.Year, _currentToday.Month, 1);
            }

            BuildCalendarMonth();
            UpdateSelectedDayDetails(_selectedDate);
            _trayService.UpdateCalendarIcon(_currentToday, todayLunar);

            if (_settings.BackgroundMode == WidgetBackgroundMode.Random)
            {
                _activeBackgroundIndex = BackgroundService.PickRandomIndex(_activeBackgroundIndex);
                ApplyBackgroundVisual(animateFade: true);
            }
        }

        if (ModeShowsClock(_settings.DisplayMode) ||
            _settings.ShapeStyle == WidgetShapeStyle.CircularMedallion ||
            IsCulturalShape(_settings.ShapeStyle))
        {
            UpdateLiveClock();
        }

        CheckDueReminders();
        CheckAutoCelebrationSchedule();

        // Lightweight O(1) desktop Z-order watchdog (no-op when already anchored beneath other apps)
        if (IsVisible && !_isSettingsPreviewActive && IsDesktopBottomModeActive())
        {
            EnsurePinnedUnderOtherWindows();
        }

        // Trim unused working-set pages every 5 minutes when idle (5 ticks = 5 minutes!)
        _idleTrimTickCounter++;
        if (_idleTrimTickCounter >= 5)
        {
            _idleTrimTickCounter = 0;
            if (_settingsWindow is null && _activeAlerts.Count == 0 && _celebrationOverlay is null)
            {
                Win32Helper.TrimWorkingSet();
            }
        }
    }

    private void CheckDueReminders()
    {
        DateTime now = DateTime.Now;
        LunarDate todayLunar = GetCachedTodayLunar();
        var dueList = _reminderService.GetDueNotifications(now, todayLunar);
        if (dueList.Count == 0) return;

        foreach (var item in dueList)
        {
            _reminderService.MarkNotifiedToday(item.Id, now.Date);
        }

        ShowReminderAlertWindow(dueList, now.Date, todayLunar, _settings.ReminderAlertPosition, isPreview: false);
    }

    public void ShowPreviewReminderAlert(ReminderAlertPosition positionMode)
    {
        DateTime today = DateTime.Today;
        LunarDate lunar = LunarCalendarEngine.GetLunarDate(today);
        var sample = new ReminderItem
        {
            Title = "Nhắc việc mẫu — Bấm \"Bỏ qua\" để đóng thông báo",
            CalendarType = ReminderCalendarType.Lunar,
            RemindTime = DateTime.Now.ToString("HH:mm")
        };
        ShowReminderAlertWindow([sample], today, lunar, positionMode, isPreview: true);
    }

    private void ShowReminderAlertWindow(
        IReadOnlyList<ReminderItem> reminders,
        DateTime solarDate,
        LunarDate lunarDate,
        ReminderAlertPosition positionMode,
        bool isPreview)
    {
        Action? onComplete = null;
        if (!isPreview && reminders.Count == 1 && reminders[0].Recurrence == ReminderRecurrence.None)
        {
            string idToComplete = reminders[0].Id;
            onComplete = () =>
            {
                _reminderService.SetCompleted(idToComplete, true);
                RefreshSelectedDayReminders();
            };
        }

        Action<int>? onSnooze = isPreview
            ? null
            : minutes => ScheduleReminderSnooze(reminders.ToList(), minutes);

        var alertWindow = new ReminderAlertWindow(
            reminders,
            solarDate,
            lunarDate,
            positionMode,
            onComplete,
            isPreview,
            onSnooze,
            muteSound: _settings.DoNotDisturbMode)
        {
            FontFamily = FontFamily
        };

        _activeAlerts.Add(alertWindow);
        alertWindow.Closed += (_, _) => _activeAlerts.Remove(alertWindow);
        alertWindow.Show();
        alertWindow.Activate();
    }

    private void ScheduleReminderSnooze(List<ReminderItem> reminders, int minutes)
    {
        var timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMinutes(Math.Clamp(minutes, 1, 60))
        };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            _snoozeTimers.Remove(timer);
            if (_isExiting) return;
            DateTime now = DateTime.Now;
            ShowReminderAlertWindow(reminders, now.Date, GetCachedTodayLunar(), _settings.ReminderAlertPosition, isPreview: false);
        };
        _snoozeTimers.Add(timer);
        timer.Start();
    }

    public void BringWidgetToFrontFromExternalLaunch()
    {
        if (!IsVisible)
        {
            ShowWidget();
        }
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }
        if (IsDesktopBottomModeActive())
        {
            EnsurePinnedUnderOtherWindows();
        }
        else
        {
            Activate();
        }
    }

    private void OpenDateLookup_Click(object sender, RoutedEventArgs e) => OpenDateLookupWindow();

    private void OpenDateLookupWindow()
    {
        if (_dateLookupWindow is { IsLoaded: true })
        {
            if (_dateLookupWindow.WindowState == WindowState.Minimized)
                _dateLookupWindow.WindowState = WindowState.Normal;
            _dateLookupWindow.Activate();
            return;
        }

        _dateLookupWindow = new DateLookupWindow(_selectedDate, pickedDate =>
        {
            if (!IsVisible) ShowWidget();
            _selectedDate = pickedDate.Date;
            _displayedMonth = new DateTime(pickedDate.Year, pickedDate.Month, 1);
            BuildCalendarMonth();
            UpdateSelectedDayDetails(_selectedDate);
        })
        {
            FontFamily = FontFamily
        };
        _dateLookupWindow.Closed += (_, _) => _dateLookupWindow = null;
        _dateLookupWindow.Show();
        _dateLookupWindow.Activate();
    }

    public (bool Success, string Message) ExportBackupToFile(string filePath)
    {
        try
        {
            SettingsService.ExportBackup(filePath, _settings, _reminderService.AllReminders);
            return (true, $"Đã sao lưu cài đặt & {_reminderService.AllReminders.Count} nhắc việc thành công!");
        }
        catch (Exception ex)
        {
            return (false, $"Không thể sao lưu: {ex.Message}");
        }
    }

    public (bool Success, string Message) ImportBackupFromFile(string filePath)
    {
        try
        {
            var payload = SettingsService.ImportBackup(filePath);
            if (payload is null)
            {
                return (false, "File sao lưu không hợp lệ hoặc bị hỏng.");
            }

            bool merged = payload.Reminders.Count > 0 && _reminderService.MergeFromCloud(payload.Reminders);
            var s = payload.Settings;
            CommitSettings(
                displayMode: s.DisplayMode,
                theme: s.Theme,
                layerMode: s.LayerMode,
                opacity: s.Opacity,
                textOpacity: s.TextOpacity,
                frameStyle: s.FrameStyle,
                shapeStyle: s.ShapeStyle,
                fontStyle: s.FontStyle,
                sizeScale: s.SizeScale,
                enableAcrylicBlur: s.EnableAcrylicBlur,
                enableDesktopEffects: s.EnableDesktopCelebrationEffects,
                enableCelebrationSound: s.EnableCelebrationSound,
                celebrationVolume: s.CelebrationVolume,
                win11WidgetOnly: s.Win11WidgetOnlyMode,
                snapEdges: s.SnapToScreenEdges,
                startWithWindows: s.StartWithWindows,
                weatherCity: s.WeatherCity ?? string.Empty,
                backgroundMode: s.BackgroundMode,
                fixedBackgroundIndex: s.FixedBackgroundIndex,
                backgroundOpacity: s.BackgroundOpacity,
                alertPosition: s.ReminderAlertPosition,
                reminderViewFilter: s.ReminderViewFilter,
                customRemindersFolder: s.CustomRemindersFolder ?? string.Empty,
                autoOpenGoogleCalendarOnAdd: s.AutoOpenGoogleCalendarOnAdd,
                showDailyProverb: s.ShowDailyProverb,
                doNotDisturbMode: s.DoNotDisturbMode);

            BuildCalendarMonth();
            UpdateSelectedDayDetails(_selectedDate);
            _settingsWindow?.SyncFromSettings(_settings);

            string remMsg = merged ? $"và nhập thêm nhắc việc ({payload.Reminders.Count} mục trong bản sao lưu)" : "(nhắc việc đã đồng bộ)";
            return (true, $"Đã khôi phục cài đặt {remMsg} thành công!");
        }
        catch (Exception ex)
        {
            return (false, $"Không thể khôi phục: {ex.Message}");
        }
    }

    private void RestoreWindowPosition()
    {
        UpdateLayout();
        double w = ActualWidth > 0 ? ActualWidth : (!double.IsNaN(Width) ? Width : 388.0);
        double h = ActualHeight > 0 ? ActualHeight : 480;

        if (_settings.Left.HasValue && _settings.Top.HasValue &&
            Win32Helper.IsPositionVisibleOnAnyScreen(this, _settings.Left.Value, _settings.Top.Value, w, h))
        {
            Left = _settings.Left.Value;
            Top = _settings.Top.Value;
        }
        else
        {
            ResetToDefaultPosition();
        }
    }

    private void ResetToDefaultPosition()
    {
        UpdateLayout();
        double w = ActualWidth > 0 ? ActualWidth : (!double.IsNaN(Width) ? Width : 388.0);
        var pos = Win32Helper.GetDefaultTopRightPosition(this, w);
        Left = pos.X;
        Top = pos.Y;
        SaveWindowPosition();
    }

    private void SaveWindowPosition()
    {
        _settings.Left = Left;
        _settings.Top = Top;
        SettingsService.Save(_settings);
    }

    private void ApplySettingsToUi(bool syncSettingsWindow = true, bool animateBgFade = false)
    {
        bool hasWallpaper = _settings.BackgroundMode != WidgetBackgroundMode.None;
        double surfaceOpacity = Math.Clamp(_settings.Opacity, 0.0, 1.0);
        double textOpacity = Math.Clamp(_settings.TextOpacity, 0.25, 1.0);

        // Keep Application.Current.Resources at 100% so SettingsWindow & ReminderAlertWindow stay solid;
        // apply independent background & text opacity solely onto MainWindow.Resources!
        bool acrylicActive = _settings.EnableAcrylicBlur;
        ThemeService.ApplyTheme(WpfApplication.Current.Resources, _settings.Theme, hasWallpaper);
        ThemeService.ApplyWidgetOpacityOverrides(Resources, WpfApplication.Current.Resources, _settings.Theme, surfaceOpacity, textOpacity, acrylicActive);

        Opacity = 1.0;
        AppLogoBorder.Opacity = textOpacity;
        WeatherIconHost.Opacity = textOpacity;
        CircleWeatherIconHost.Opacity = textOpacity;
        BlocWeatherIconHost.Opacity = textOpacity;
        ScrollWeatherIconHost.Opacity = textOpacity;
        MoonWeatherIconHost.Opacity = textOpacity;
        MonthSelectCombo.Opacity = textOpacity;
        YearSelectCombo.Opacity = textOpacity;

        ApplyDisplayModeLayout();
        ApplyRemindersCollapsedVisual();
        ApplyBackgroundVisual(animateBgFade);
        ApplyFrameStyle();
        ApplyAcrylicBlur();
        ApplyFontStyle();
        if (_lastWeather is not null)
        {
            PopulateWeatherForecastStrip(_lastWeather.DailyForecast);
        }
        if (IsLoaded)
        {
            ApplySmallScreenFit();
            UpdateAcrylicBackdropViewport();
        }

        LockButton.Content = _settings.IsPositionLocked ? "\uE72E" : "\uE785";
        LockButton.ToolTip = _settings.IsPositionLocked ? "Đang khóa vị trí (bấm để mở khóa)" : "Khóa vị trí kéo thả";
        CircleLockBtn.Content = LockButton.Content;
        CircleLockBtn.ToolTip = LockButton.ToolTip;
        BlocLockBtn.Content = LockButton.Content;
        BlocLockBtn.ToolTip = LockButton.ToolTip;
        ScrollLockBtn.Content = LockButton.Content;
        ScrollLockBtn.ToolTip = LockButton.ToolTip;
        MoonLockBtn.Content = LockButton.Content;
        MoonLockBtn.ToolTip = LockButton.ToolTip;
        DragHeaderBar.Cursor = _settings.IsPositionLocked ? WpfCursors.Arrow : WpfCursors.SizeAll;
        DragGripIcon.Opacity = _settings.IsPositionLocked ? 0.14 : 0.45;

        MenuDoNotDisturbItem.IsChecked = _settings.DoNotDisturbMode;
        _trayService.SyncState(_settings, IsVisible);
        if (syncSettingsWindow)
        {
            _settingsWindow?.SyncFromSettings(_settings);
        }
    }

    private void ApplyRemindersCollapsedVisual()
    {
        bool collapsed = _settings.IsRemindersCollapsed;
        RemindersBodyPanel.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        RemindersHeaderGrid.Margin = collapsed ? new Thickness(0) : new Thickness(0, 0, 0, 4);
        ToggleRemindersButton.Content = collapsed ? "\uE70D" : "\uE70E";
        ToggleRemindersButton.ToolTip = collapsed
            ? "Mở rộng phần nhắc việc"
            : "Thu nhỏ phần nhắc việc cho gọn";
    }

    private void ToggleReminders_Click(object sender, RoutedEventArgs e)
    {
        _settings.IsRemindersCollapsed = !_settings.IsRemindersCollapsed;
        if (_settings.IsRemindersCollapsed)
        {
            AddReminderForm.Visibility = Visibility.Collapsed;
        }
        SettingsService.Save(_settings);
        ApplyRemindersCollapsedVisual();
    }

    private void ApplyDisplayModeLayout()
    {
        bool isFull = _settings.DisplayMode == WidgetDisplayMode.FullCalendar;
        bool isAuspicious = _settings.DisplayMode == WidgetDisplayMode.AuspiciousInfo;
        bool showVanNien = isFull || isAuspicious;
        bool showClockCard = ModeShowsClock(_settings.DisplayMode);
        bool showWeather = ModeUsesWeather(_settings.DisplayMode, _settings.ShapeStyle);
        bool showMonthCard = _settings.IsBlocMonthExpanded;

        // 4 modes: Gọn (Clock), Hoàng đạo (VanNien), Thời tiết (Clock+Weather), Đầy đủ (Clock+Weather+VanNien+Month)
        MainProverbCard.Visibility = _settings.ShowDailyProverb ? Visibility.Visible : Visibility.Collapsed;
        BlocProverbCard.Visibility = _settings.ShowDailyProverb ? Visibility.Visible : Visibility.Collapsed;
        MoonProverbCard.Visibility = _settings.ShowDailyProverb ? Visibility.Visible : Visibility.Collapsed;
        VanNienInfoStrip.Visibility = showVanNien ? Visibility.Visible : Visibility.Collapsed;
        ClockWeatherCard.Visibility = showClockCard ? Visibility.Visible : Visibility.Collapsed;
        ClockWeatherDivider.Visibility = (showClockCard && showWeather) ? Visibility.Visible : Visibility.Collapsed;
        WeatherSection.Visibility = (showClockCard && showWeather) ? Visibility.Visible : Visibility.Collapsed;
        if (!showClockCard || !showWeather)
        {
            WeatherForecastPanel.Visibility = Visibility.Collapsed;
            ToggleForecastButton.Content = "\uE70D";
        }

        // Circular Medallion & Cultural Shapes: show live Weather when Weather/Full mode is active
        CircleWeatherDivider.Visibility = Visibility.Visible;
        CircleWeatherPanel.Visibility = showWeather ? Visibility.Visible : Visibility.Collapsed;
        CircleCompactDateText.Visibility = showWeather ? Visibility.Collapsed : Visibility.Visible;
        BlocWeatherPanel.Visibility = showWeather ? Visibility.Visible : Visibility.Collapsed;
        ScrollWeatherPanel.Visibility = showWeather ? Visibility.Visible : Visibility.Collapsed;
        MoonWeatherPanel.Visibility = showWeather ? Visibility.Visible : Visibility.Collapsed;

        MonthlyCalendarCard.Visibility = showMonthCard ? Visibility.Visible : Visibility.Collapsed;

        ToggleMonthCardButton.Content = showMonthCard ? "\uE70E" : "\uE70D";
        ToggleMonthCardButton.ToolTip = showMonthCard
            ? "Thu gọn bảng lịch tháng bên dưới"
            : "Mở rộng bảng lịch tháng bên dưới";

        if (showClockCard || _settings.ShapeStyle == WidgetShapeStyle.CircularMedallion || IsCulturalShape(_settings.ShapeStyle))
        {
            UpdateLiveClock();
        }

        if (showMonthCard)
        {
            if (_calendarDays.Count == 0)
            {
                BuildCalendarMonth();
            }
        }
        else if (_calendarDays.Count > 0)
        {
            // Release 42 CalendarDayItem visual trees when monthly grid is collapsed
            _calendarDays.Clear();
        }

        if (showWeather)
        {
            if (!_weatherTimer.IsEnabled) _weatherTimer.Start();
        }
        else
        {
            _weatherTimer.Stop();
        }
    }

    private void UpdateLiveClock()
    {
        DateTime now = DateTime.Now;
        string timeText = now.ToString("HH:mm");
        if (LiveClockTimeText.Text != timeText)
        {
            LiveClockTimeText.Text = timeText;
        }
        if (CircleClockText.Text != timeText)
        {
            CircleClockText.Text = timeText;
        }
        if (BlocClockText.Text != timeText) BlocClockText.Text = timeText;
        if (ScrollClockText.Text != timeText) ScrollClockText.Text = timeText;
        if (MoonClockText.Text != timeText) MoonClockText.Text = timeText;
        // Update subtle analog watch hands behind text in Circular Medallion view (minute precision)
        double minuteAngle = now.Minute * 6.0;
        double hourAngle = (now.Hour % 12) * 30.0 + now.Minute * 0.5;
        if (Math.Abs(CircleMinuteHandRotate.Angle - minuteAngle) > 0.01)
        {
            CircleMinuteHandRotate.Angle = minuteAngle;
        }
        if (Math.Abs(CircleHourHandRotate.Angle - hourAngle) > 0.01)
        {
            CircleHourHandRotate.Angle = hourAngle;
        }
        string todayWeekday = LunarCalendarEngine.GetVietnameseDayOfWeek(now.DayOfWeek);
        string dateLine = $"{todayWeekday}, {now:dd/MM/yyyy}";
        if (LiveClockDateLineText.Text != dateLine)
        {
            LiveClockDateLineText.Text = dateLine;
        }
        string compactCircleDate = $"{todayWeekday}, {now:dd/MM}";
        if (CircleCompactDateText.Text != compactCircleDate)
        {
            CircleCompactDateText.Text = compactCircleDate;
        }
        var (hourCanChi, isHourHoangDao) = LunarCalendarEngine.GetCurrentHourInfo(now);
        string subLine = $"Giờ {hourCanChi}";
        if (LiveClockSubLineText.Text != subLine)
        {
            LiveClockSubLineText.Text = subLine;
        }
        if (ScrollHourCanChiText.Text != subLine)
        {
            ScrollHourCanChiText.Text = subLine;
        }
        ClockHoangDaoPill.Visibility = isHourHoangDao ? Visibility.Visible : Visibility.Collapsed;
    }

    private async Task RefreshWeatherAsync(bool forceResolveLocation)
    {
        _weatherCts?.Cancel();
        _weatherCts?.Dispose();
        _weatherCts = new CancellationTokenSource();
        CancellationToken ct = _weatherCts.Token;

        try
        {
            if (_lastWeather is null || forceResolveLocation)
            {
                WeatherDescText.Text = "Đang tải thời tiết...";
                WeatherLocationText.Text = string.IsNullOrWhiteSpace(_settings.WeatherCity)
                    ? "Đang xác định vị trí..."
                    : $"Đang tìm {_settings.WeatherCity}...";
            }

            double lat, lon;
            string locationName;

            if (!forceResolveLocation &&
                _settings.WeatherLatitude.HasValue &&
                _settings.WeatherLongitude.HasValue &&
                !string.IsNullOrWhiteSpace(_settings.WeatherResolvedLocation))
            {
                lat = _settings.WeatherLatitude.Value;
                lon = _settings.WeatherLongitude.Value;
                locationName = _settings.WeatherResolvedLocation;
            }
            else
            {
                var resolved = await WeatherService.ResolveLocationAsync(_settings.WeatherCity, ct);
                lat = resolved.Lat;
                lon = resolved.Lon;
                locationName = resolved.LocationName;

                _settings.WeatherLatitude = lat;
                _settings.WeatherLongitude = lon;
                _settings.WeatherResolvedLocation = locationName;
                SettingsService.Save(_settings);
                _settingsWindow?.UpdateResolvedLocationStatus(_settings.WeatherResolvedLocation);
            }

            WeatherInfo info = await WeatherService.FetchWeatherAsync(lat, lon, locationName, ct);
            if (ct.IsCancellationRequested) return;

            _lastWeather = info;
            WeatherIconHost.Content = WeatherIconFactory.CreateIcon(info.WeatherCode, info.IsDay);
            CircleWeatherIconHost.Content = WeatherIconFactory.CreateIcon(info.WeatherCode, info.IsDay);
            CircleWeatherText.Text = $"{info.TemperatureDisplay} · {info.Description}";
            BlocWeatherIconHost.Content = WeatherIconFactory.CreateIcon(info.WeatherCode, info.IsDay);
            BlocWeatherText.Text = $"{info.TemperatureDisplay} · {info.Description}";
            ScrollWeatherIconHost.Content = WeatherIconFactory.CreateIcon(info.WeatherCode, info.IsDay);
            ScrollWeatherText.Text = $"{info.TemperatureDisplay} · {info.Description}";
            MoonWeatherIconHost.Content = WeatherIconFactory.CreateIcon(info.WeatherCode, info.IsDay);
            MoonWeatherText.Text = $"{info.TemperatureDisplay} · {info.Description}";
            ApplyWeatherOrbMood(info.WeatherCode, info.IsDay);
            WeatherTempText.Text = info.TemperatureDisplay;
            WeatherDescText.Text = info.Description;
            WeatherLocationText.Text = info.LocationName;
            WeatherUpdatedTimeText.Text = $"{info.UpdatedAt:HH:mm}";
            WeatherUpdatedBadge.Visibility = Visibility.Visible;
            WeatherFeelsLikeChipText.Text = $"Cảm giác {Math.Round(info.ApparentTemperatureC):0}°";
            WeatherHumidityChipText.Text = $"{info.HumidityPercent}%";
            WeatherWindChipText.Text = $"{Math.Round(info.WindSpeedKmh):0} km/h";
            WeatherStatChipsPanel.Visibility = Visibility.Visible;
            WeatherDetailsText.Visibility = Visibility.Collapsed;
            WeatherRangeText.Text = info.RangeDisplay;
            PopulateWeatherForecastStrip(info.DailyForecast);
        }
        catch (OperationCanceledException)
        {
            // Superseded by newer refresh
        }
        catch
        {
            if (_lastWeather is null)
            {
                WeatherIconHost.Content = WeatherIconFactory.CreateIcon(3, isDay: true);
                WeatherTempText.Text = "--°C";
                WeatherDescText.Text = "Không có kết nối";
                WeatherLocationText.Text = "Bấm làm mới để thử tải lại thời tiết";
                WeatherUpdatedBadge.Visibility = Visibility.Collapsed;
                WeatherStatChipsPanel.Visibility = Visibility.Collapsed;
                WeatherDetailsText.Visibility = Visibility.Visible;
                WeatherDetailsText.Text = "Kiểm tra mạng hoặc địa điểm trong Cài đặt";
                WeatherRangeText.Text = "↓--° ↑--°";
            }
        }
    }

    private void PopulateWeatherForecastStrip(IReadOnlyList<DailyForecastItem>? forecast)
    {
        WeatherForecastGrid.Children.Clear();
        if (forecast is null || forecast.Count == 0)
        {
            ToggleForecastButton.Visibility = Visibility.Collapsed;
            WeatherForecastPanel.Visibility = Visibility.Collapsed;
            return;
        }

        ToggleForecastButton.Visibility = Visibility.Visible;
        var primaryBrush = GetWidgetBrush("TextPrimaryBrush");
        var secondaryBrush = GetWidgetBrush("TextSecondaryBrush");
        var mutedBrush = GetWidgetBrush("TextMutedBrush");
        var goldBrush = GetWidgetBrush("AccentGoldBrush");
        var headerBg = GetWidgetBrush("HeaderBgBrush");
        var rainBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(56, 189, 248));
        rainBrush.Freeze();

        for (int i = 0; i < forecast.Count; i++)
        {
            var day = forecast[i];
            string dayLabel = i == 0
                ? "Hôm nay"
                : day.Date.DayOfWeek switch
                {
                    DayOfWeek.Monday => "T2",
                    DayOfWeek.Tuesday => "T3",
                    DayOfWeek.Wednesday => "T4",
                    DayOfWeek.Thursday => "T5",
                    DayOfWeek.Friday => "T6",
                    DayOfWeek.Saturday => "T7",
                    DayOfWeek.Sunday => "CN",
                    _ => $"{day.Date:dd/MM}"
                };

            var colStack = new StackPanel
            {
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            colStack.Children.Add(new TextBlock
            {
                Text = dayLabel,
                FontSize = 8.8,
                FontWeight = i == 0 ? FontWeights.Bold : FontWeights.SemiBold,
                Foreground = i == 0 ? goldBrush : secondaryBrush,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center
            });

            var iconBox = new Viewbox
            {
                Width = 20,
                Height = 20,
                Stretch = Stretch.Uniform,
                Margin = new Thickness(0, 2, 0, 2),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                Child = new ContentControl
                {
                    Width = 32,
                    Height = 32,
                    Content = WeatherIconFactory.CreateIcon(day.WeatherCode, isDay: true)
                }
            };
            colStack.Children.Add(iconBox);

            colStack.Children.Add(new TextBlock
            {
                Text = $"{Math.Round(day.MinTempC):0}°/{Math.Round(day.MaxTempC):0}°",
                FontSize = 8.9,
                FontWeight = FontWeights.SemiBold,
                Foreground = primaryBrush,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center
            });

            colStack.Children.Add(new TextBlock
            {
                Text = $"Mưa {day.RainProbabilityPercent}%",
                FontSize = 7.9,
                FontWeight = day.RainProbabilityPercent >= 50 ? FontWeights.Bold : FontWeights.Normal,
                Foreground = day.RainProbabilityPercent >= 40 ? rainBrush : mutedBrush,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                Margin = new Thickness(0, 1, 0, 0)
            });

            var (desc, _) = WeatherService.MapWeatherCode(day.WeatherCode, isDay: true);
            var cellBorder = new Border
            {
                Background = i == 0 ? headerBg : System.Windows.Media.Brushes.Transparent,
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(2, 4, 2, 4),
                Margin = new Thickness(1, 0, 1, 0),
                ToolTip = $"{day.Date:dd/MM}: {desc} · Thấp {Math.Round(day.MinTempC):0}° / Cao {Math.Round(day.MaxTempC):0}° · Xác suất mưa {day.RainProbabilityPercent}%",
                Child = colStack
            };
            WeatherForecastGrid.Children.Add(cellBorder);
        }
    }

    private void ToggleForecast_Click(object sender, RoutedEventArgs e)
    {
        bool opening = WeatherForecastPanel.Visibility != Visibility.Visible;
        WeatherForecastPanel.Visibility = opening ? Visibility.Visible : Visibility.Collapsed;
        ToggleForecastButton.Content = opening ? "\uE70E" : "\uE70D";
    }

    private void MenuDoNotDisturb_Click(object sender, RoutedEventArgs e) => ToggleDoNotDisturb();

    private void ToggleDoNotDisturb()
    {
        _settings.DoNotDisturbMode = !_settings.DoNotDisturbMode;
        if (_settings.DoNotDisturbMode)
        {
            StopDesktopCelebration(smooth: true);
        }
        SettingsService.Save(_settings);
        MenuDoNotDisturbItem.IsChecked = _settings.DoNotDisturbMode;
        _trayService.SyncState(_settings, IsVisible);
    }

    private void ApplyWeatherOrbMood(int weatherCode, bool isDay)
    {
        System.Windows.Media.Color halo = !isDay
            ? System.Windows.Media.Color.FromArgb(46, 99, 102, 241)
            : weatherCode switch
            {
                0 or 1 => System.Windows.Media.Color.FromArgb(52, 251, 191, 36),
                >= 51 and <= 82 => System.Windows.Media.Color.FromArgb(48, 56, 189, 248),
                >= 95 => System.Windows.Media.Color.FromArgb(52, 234, 179, 8),
                _ => System.Windows.Media.Color.FromArgb(40, 148, 163, 184)
            };
        var brush = new SolidColorBrush(halo);
        brush.Freeze();
        WeatherIconOrb.Background = brush;
    }

    private void ApplyLayerMode()
    {
        // While SettingsWindow is open for live preview, keep MainWindow clearly visible beside it
        // instead of pushing it to HWND_BOTTOM / behind open windows on every preview click!
        if (_isSettingsPreviewActive)
        {
            _suppressBottomForce = true;
            try
            {
                Win32Helper.SetWin11DesktopWidgetPinning(this, enable: false);
                if (!Topmost) Topmost = true;
                Win32Helper.SetTopMostZOrder(this);
            }
            finally
            {
                _suppressBottomForce = false;
            }
            return;
        }

        if (_settings.Win11WidgetOnlyMode)
        {
            Topmost = false;
            _suppressBottomForce = true;
            try
            {
                Win32Helper.SetWin11DesktopWidgetPinning(this, enable: true);
            }
            finally
            {
                _suppressBottomForce = false;
            }
            return;
        }

        _suppressBottomForce = true;
        try
        {
            Win32Helper.SetWin11DesktopWidgetPinning(this, enable: false);

            switch (_settings.LayerMode)
            {
                case WidgetLayerMode.AlwaysOnTop:
                    Topmost = true;
                    Win32Helper.SetTopMostZOrder(this);
                    break;

                case WidgetLayerMode.Normal:
                    Topmost = false;
                    Win32Helper.SetNormalZOrder(this);
                    break;

                case WidgetLayerMode.DesktopBottom:
                default:
                    Topmost = false;
                    Win32Helper.SendToDesktopBottom(this);
                    break;
            }
        }
        finally
        {
            _suppressBottomForce = false;
        }
    }

    private void BuildCalendarMonth()
    {
        if (!_settings.IsBlocMonthExpanded)
        {
            if (_calendarDays.Count > 0) _calendarDays.Clear();
            return;
        }

        EnsureMonthYearSelectorsInitialized();
        _calendarDays.Clear();

        DateTime firstOfMonth = new(_displayedMonth.Year, _displayedMonth.Month, 1);
        int startOffset = ((int)firstOfMonth.DayOfWeek + 6) % 7;
        DateTime gridStart = firstOfMonth.AddDays(-startOffset);

        for (int i = 0; i < 42; i++)
        {
            DateTime date = gridStart.AddDays(i);
            LunarDate lunar = LunarCalendarEngine.GetLunarDate(date);
            var dayReminders = _reminderService.GetRemindersForDate(date, lunar);
            _calendarDays.Add(new CalendarDayItem
            {
                SolarDate = date,
                Lunar = lunar,
                IsCurrentMonth = date.Month == _displayedMonth.Month && date.Year == _displayedMonth.Year,
                IsToday = date.Date == _currentToday.Date,
                IsSelected = date.Date == _selectedDate.Date,
                ReminderCount = dayReminders.Count,
                ReminderTitles = dayReminders.Select(r => r.Title).ToList()
            });
        }

        CalendarMonthTitle.Text = $"THÁNG {_displayedMonth.Month} - {_displayedMonth.Year}";
        SyncMonthYearCombos();
    }

    private void UpdateSelectedDayDetails(DateTime solarDate)
    {
        _selectedDate = solarDate.Date;
        bool isOtherDay = _selectedDate.Date != _currentToday.Date;
        // Avoid showing duplicate "Hôm nay" buttons simultaneously in Header & Clock card!
        bool clockCardVisible = ModeShowsClock(_settings.DisplayMode);
        HeaderTodayButton.Visibility = (isOtherDay && !clockCardVisible) ? Visibility.Visible : Visibility.Collapsed;
        ClockTodayButton.Visibility = isOtherDay ? Visibility.Visible : Visibility.Collapsed;
        LunarDate lunar = LunarCalendarEngine.GetLunarDate(_selectedDate);
        string weekday = LunarCalendarEngine.GetVietnameseDayOfWeek(_selectedDate.DayOfWeek);

        // Left: Dương Lịch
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

        // Top-left symmetric Tiết Khí pill
        HeroSolarTermText.Text = !string.IsNullOrWhiteSpace(lunar.SolarTerm)
            ? $"Tiết {lunar.SolarTerm}"
            : string.Empty;
        HeroSolarTermPill.Visibility = !string.IsNullOrWhiteSpace(lunar.SolarTerm)
            ? Visibility.Visible
            : Visibility.Collapsed;

        // Sync Circular Medallion View live data
        CircleSolarDayText.Text = _selectedDate.Day.ToString();
        CircleSolarSubText.Text = $"Thg {_selectedDate.Month} · {_selectedDate.Year}";
        CircleWeekdayText.Text = !string.IsNullOrEmpty(lunar.HolidayName) ? lunar.HolidayName : weekday;
        CircleWeekdayText.Foreground = !string.IsNullOrEmpty(lunar.HolidayName) || _selectedDate.DayOfWeek == DayOfWeek.Sunday
            ? GetWidgetBrush("SundayBrush")
            : GetWidgetBrush("TextSecondaryBrush");
        CircleLunarDayText.Text = lunar.Day.ToString();
        CircleLunarMonthText.Text = $"Thg {lunar.MonthName} {lunar.YearCanChi}";
        CircleLunarCanChiText.Text = $"Ngày {lunar.DayCanChi}";
        CircleTodayBtn.Visibility = _selectedDate.Date != _currentToday.Date ? Visibility.Visible : Visibility.Collapsed;
        string qTag = lunar.Quality == DayQuality.HoangDao ? "Hoàng đạo" : (lunar.Quality == DayQuality.HacDao ? "Hắc đạo" : "Bình thường");
        CircleMetaPillText.Text = !string.IsNullOrWhiteSpace(lunar.SolarTerm)
            ? $"Tiết {lunar.SolarTerm} · {qTag}"
            : qTag;
        CircleLockBtn.Content = _settings.IsPositionLocked ? "\uE72E" : "\uE785";

        // Sync Cultural Shapes (Lịch Xé Bloc, Cuốn Thư Dọc, Tuần Trăng Âm Lịch)
        UpdateCulturalShapesDayData(_selectedDate, lunar, weekday, qTag, isOtherDay);

        // Right: Âm Lịch + Combined Vietnamese Lunar Tết & National Holidays Festival Check
        var festival = HolidayService.GetFestivalInfo(_selectedDate, lunar);
        HeroLunarDayText.Text = lunar.Day.ToString();
        HeroLunarMonthYearText.Text = festival?.ShortLunarLabel ?? $"Tháng {lunar.MonthName} năm {lunar.YearCanChi}";
        HeroLunarCanChiText.Text = $"Ngày {lunar.DayCanChi} - Tháng {lunar.MonthCanChi}";

        ApplyFestiveLunarVisual(festival);

        if (lunar.Quality == DayQuality.HoangDao)
        {
            var brush = GetWidgetBrush("HoangDaoBrush");
            LunarQualityPillText.Text = "Hoàng đạo";
            LunarQualityPillText.Foreground = brush;
            LunarQualityDot.Fill = brush;
            LunarQualityPill.Visibility = Visibility.Visible;
        }
        else if (lunar.Quality == DayQuality.HacDao)
        {
            var brush = GetWidgetBrush("HacDaoBrush");
            LunarQualityPillText.Text = "Hắc đạo";
            LunarQualityPillText.Foreground = brush;
            LunarQualityDot.Fill = brush;
            LunarQualityPill.Visibility = Visibility.Visible;
        }
        else
        {
            LunarQualityPill.Visibility = Visibility.Collapsed;
        }

        // Mode 1 Info Strip (Mệnh ngày, Giờ hoàng đạo, Tuổi xung)
        string qualityLower = lunar.Quality switch
        {
            DayQuality.HoangDao => "Ngày hoàng đạo",
            DayQuality.HacDao => "Ngày hắc đạo",
            _ => "Ngày bình thường"
        };
        DayElementRun.Text = $"{lunar.DayElement} - {qualityLower}";
        AuspiciousHoursRun.Text = lunar.AuspiciousHours;
        ClashingAgesRun.Text = lunar.ClashingAges;

        foreach (var day in _calendarDays)
        {
            day.IsSelected = day.SolarDate.Date == _selectedDate;
        }

        RefreshSelectedDayReminders(lunar);
        UpdateReminderPreview();
    }

    private void CheckAutoCelebrationSchedule()
    {
        if (!_settings.EnableDesktopCelebrationEffects || _settings.DoNotDisturbMode || _celebrationOverlay is not null)
        {
            return;
        }

        DateTime now = DateTime.Now;
        LunarDate todayLunar = GetCachedTodayLunar();
        string? slotKey = DesktopCelebrationOverlay.GetAutoCelebrationSlotKey(now, todayLunar, out var mode);
        if (slotKey is null || mode == DesktopCelebrationMode.None)
        {
            return;
        }

        if (string.Equals(_lastAutoCelebrationSlotKey, slotKey, StringComparison.Ordinal))
        {
            return;
        }

        // Respect fullscreen apps (movies, presentations, games): defer automatic playback cleanly!
        if (Win32Helper.IsOtherAppFullscreen())
        {
            return;
        }

        _lastAutoCelebrationSlotKey = slotKey;
        Dispatcher.BeginInvoke(() => TriggerDesktopCelebration(mode, 18.0));
    }

    public void TriggerDesktopCelebration(DesktopCelebrationMode mode, double durationSeconds = 15.0)
    {
        if (mode == DesktopCelebrationMode.None) return;
        StopDesktopCelebration();
        bool playAudio = _settings.EnableCelebrationSound && !_settings.DoNotDisturbMode;
        _celebrationOverlay = new DesktopCelebrationOverlay(mode, durationSeconds, playAudio, _settings.CelebrationVolume);
        _celebrationOverlay.Closed += (_, _) =>
        {
            _celebrationOverlay = null;
            // Immediately reclaim temporary overlay bitmap/canvas RAM back to Windows!
            Dispatcher.BeginInvoke(Win32Helper.TrimWorkingSet);
        };
        _celebrationOverlay.Show();
    }

    public void StopDesktopCelebration(bool smooth = false)
    {
        if (_celebrationOverlay is not null)
        {
            var overlay = _celebrationOverlay;
            if (smooth)
            {
                overlay.BeginSmoothStop();
                return;
            }

            _celebrationOverlay = null;
            try
            {
                overlay.StopAndCleanup();
                overlay.Close();
            }
            catch { }
        }
    }

    private void MenuEffectTet_Click(object sender, RoutedEventArgs e) =>
        TriggerDesktopCelebration(DesktopCelebrationMode.TetFireworks, 18.0);

    private void MenuEffect30April_Click(object sender, RoutedEventArgs e) =>
        TriggerDesktopCelebration(DesktopCelebrationMode.Reunification30AprilFireworks, 18.0);

    private void MenuEffectMidAutumn_Click(object sender, RoutedEventArgs e) =>
        TriggerDesktopCelebration(DesktopCelebrationMode.MidAutumnMoonLanterns, 18.0);

    private void MenuEffectChristmas_Click(object sender, RoutedEventArgs e) =>
        TriggerDesktopCelebration(DesktopCelebrationMode.ChristmasSnowfall, 18.0);

    private void MenuEffectStop_Click(object sender, RoutedEventArgs e) =>
        StopDesktopCelebration(smooth: true);

    private void MenuExit_Click(object sender, RoutedEventArgs e) =>
        ExitApplication();

    private static readonly System.Windows.Media.Effects.DropShadowEffect SoftDayDepthShadow = CreateSoftDayDepthShadow();

    private static System.Windows.Media.Effects.DropShadowEffect CreateSoftDayDepthShadow()
    {
        var fx = new System.Windows.Media.Effects.DropShadowEffect
        {
            BlurRadius = 8,
            ShadowDepth = 1.5,
            Opacity = 0.16,
            Color = System.Windows.Media.Colors.Black
        };
        fx.Freeze();
        return fx;
    }

    private void ApplyFestiveLunarVisual(LunarFestivalInfo? festival)
    {
        if (festival is null)
        {
            if (!_wasFestiveVisualActive)
            {
                return;
            }
            _wasFestiveVisualActive = false;
            FestiveCornerMotifsHost.BeginAnimation(OpacityProperty, null);
            FestiveCornerMotifsHost.Opacity = 1.0;
            FestiveHeroOverlay.Visibility = Visibility.Collapsed;
            FestiveHeroBanner.Visibility = Visibility.Collapsed;
            WideFestiveBanner.Visibility = Visibility.Collapsed;
            HeroSolarDayText.Foreground = GetWidgetBrush("BigSolarNumBrush");
            HeroSolarDayText.Effect = SoftDayDepthShadow;
            HeroLunarDayText.Foreground = GetWidgetBrush("BigLunarNumBrush");
            HeroLunarDayText.Effect = SoftDayDepthShadow;
            // Restore only sub-card borders without re-triggering window Width/Height/SizeToContent layout!
            RestoreSubCardBordersAfterFestival();
            return;
        }

        _wasFestiveVisualActive = true;

        var palette = FestivalVisualFactory.GetPalette(festival.Mood);
        bool isGrandFestive = festival.Tier is LunarFestivalTier.TetNguyenDan or LunarFestivalTier.NationalHoliday;

        FestiveHeroBg.Background = palette.HeroOverlayBrush;
        FestiveHeroOverlay.Visibility = Visibility.Visible;

        // Hide corner ornaments on CircularMedallion (HeroSectionCard is collapsed) or when widget is hidden to avoid wasted GPU ticks!
        bool showCorners = _settings.ShapeStyle is not (WidgetShapeStyle.ArchDome or WidgetShapeStyle.CircularMedallion) && !IsCulturalShape(_settings.ShapeStyle) && (!IsLoaded || IsVisible);
        FestiveCornerMotifsHost.Visibility = showCorners ? Visibility.Visible : Visibility.Collapsed;

        // Mood-matched vector corner ornaments (Hoa mai / Sao vàng / Hoa sen / Trăng rằm / Trái tim / Tuyết)
        FestiveCornerTopLeft.Data = palette.CornerMotifGeometry;
        FestiveCornerTopLeft.Stroke = palette.CornerStrokeBrush;
        FestiveCornerBottomRight.Data = palette.CornerMotifGeometry;
        FestiveCornerBottomRight.Stroke = palette.CornerStrokeBrush;

        if (showCorners)
        {
            // Low-CPU 12 FPS gentle breathing pulse (5× fewer WPF compositor wakeups than default 60 FPS!)
            var pulseAnim = new DoubleAnimation
            {
                From = palette.PulseMinOpacity,
                To = 1.0,
                Duration = TimeSpan.FromSeconds(palette.PulseDurationSeconds),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            Timeline.SetDesiredFrameRate(pulseAnim, 12);
            FestiveCornerMotifsHost.BeginAnimation(OpacityProperty, pulseAnim);
        }
        else
        {
            FestiveCornerMotifsHost.BeginAnimation(OpacityProperty, null);
        }

        bool strokeOnlyEmblem = festival.Mood is FestivalMood.WinterChristmas or FestivalMood.TetSpring;
        bool isWideShape = _settings.ShapeStyle == WidgetShapeStyle.HorizontalWide;

        if (isWideShape)
        {
            // HorizontalWide: detach holiday banner to full-width bottom strip (like Reminders) so top 2 columns stay 100% balanced!
            FestiveHeroBanner.Visibility = Visibility.Collapsed;
            WideFestiveBanner.Background = palette.BannerBgBrush;
            WideFestiveBanner.BorderBrush = palette.BannerBorderBrush;
            WideFestiveTitleText.Text = festival.BadgeTitle;
            WideFestiveTitleText.Foreground = palette.TitleBrush;
            WideFestiveGreetingText.Text = festival.GreetingLine;
            WideFestiveEmblemLeft.Data = palette.BannerEmblemGeometry;
            WideFestiveEmblemRight.Data = palette.BannerEmblemGeometry;
            WideFestiveEmblemLeft.Stroke = palette.EmblemBrush;
            WideFestiveEmblemRight.Stroke = palette.EmblemBrush;
            WideFestiveEmblemLeft.StrokeThickness = strokeOnlyEmblem ? 1.2 : 0.4;
            WideFestiveEmblemRight.StrokeThickness = strokeOnlyEmblem ? 1.2 : 0.4;
            WideFestiveEmblemLeft.Fill = strokeOnlyEmblem ? System.Windows.Media.Brushes.Transparent : palette.EmblemBrush;
            WideFestiveEmblemRight.Fill = strokeOnlyEmblem ? System.Windows.Media.Brushes.Transparent : palette.EmblemBrush;
            WideFestiveBanner.Visibility = Visibility.Visible;
        }
        else
        {
            WideFestiveBanner.Visibility = Visibility.Collapsed;
            FestiveHeroBanner.Background = palette.BannerBgBrush;
            FestiveHeroBanner.BorderBrush = palette.BannerBorderBrush;
            FestiveBannerTitleText.Text = festival.BadgeTitle;
            FestiveBannerTitleText.Foreground = palette.TitleBrush;
            FestiveBannerGreetingText.Text = festival.GreetingLine;
            FestiveEmblemLeft.Data = palette.BannerEmblemGeometry;
            FestiveEmblemRight.Data = palette.BannerEmblemGeometry;
            FestiveEmblemLeft.Stroke = palette.EmblemBrush;
            FestiveEmblemRight.Stroke = palette.EmblemBrush;
            FestiveEmblemLeft.StrokeThickness = strokeOnlyEmblem ? 1.15 : 0.4;
            FestiveEmblemRight.StrokeThickness = strokeOnlyEmblem ? 1.15 : 0.4;
            FestiveEmblemLeft.Fill = strokeOnlyEmblem ? System.Windows.Media.Brushes.Transparent : palette.EmblemBrush;
            FestiveEmblemRight.Fill = strokeOnlyEmblem ? System.Windows.Media.Brushes.Transparent : palette.EmblemBrush;
            FestiveHeroBanner.Visibility = Visibility.Visible;
        }

        var festiveBorderThickness = new Thickness(isGrandFestive ? 1.5 : 1.25);
        HeroSectionCard.BorderBrush = palette.BannerBorderBrush;
        HeroSectionCard.BorderThickness = festiveBorderThickness;
        if (isWideShape)
        {
            // Keep whichever top-right card sits beside HeroSectionCard visually symmetric in border color & weight!
            if (_settings.DisplayMode == WidgetDisplayMode.AuspiciousInfo)
            {
                VanNienInfoStrip.BorderBrush = palette.BannerBorderBrush;
                VanNienInfoStrip.BorderThickness = festiveBorderThickness;
            }
            else
            {
                ClockWeatherCard.BorderBrush = palette.BannerBorderBrush;
                ClockWeatherCard.BorderThickness = festiveBorderThickness;
            }
        }

        // Reset both big day numbers before applying mood-matched glow on Grand Tết / National Holidays
        HeroSolarDayText.Foreground = GetWidgetBrush("BigSolarNumBrush");
        HeroSolarDayText.Effect = null;
        HeroLunarDayText.Foreground = GetWidgetBrush("BigLunarNumBrush");
        HeroLunarDayText.Effect = null;

        if (isGrandFestive)
        {
            var glow = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = palette.NumberGlowColor,
                BlurRadius = 10,
                ShadowDepth = 0,
                Opacity = 0.85
            };

            if (festival.IsSolarHighlight)
            {
                HeroSolarDayText.Foreground = palette.NumberHighlightBrush;
                HeroSolarDayText.Effect = glow;
            }
            else
            {
                HeroLunarDayText.Foreground = palette.NumberHighlightBrush;
                HeroLunarDayText.Effect = glow;
            }
        }
    }

    private void RefreshSelectedDayReminders(LunarDate? precomputedLunar = null)
    {
        LunarDate lunar = precomputedLunar ?? LunarCalendarEngine.GetLunarDate(_selectedDate);
        var items = _reminderService.GetDisplayReminders(_settings.ReminderViewFilter, _selectedDate, lunar);

        _selectedDayReminders.Clear();
        foreach (var item in items)
        {
            _selectedDayReminders.Add(item);
        }

        RemindersHeaderText.Text = _settings.ReminderViewFilter switch
        {
            ReminderViewFilter.All => "TẤT CẢ NHẮC VIỆC",
            ReminderViewFilter.ByWeek => FormatWeekHeader(_selectedDate),
            _ => $"NHẮC VIỆC NGÀY {_selectedDate:dd/MM}"
        };

        EmptyRemindersText.Text = _settings.ReminderViewFilter switch
        {
            ReminderViewFilter.All => "Chưa có nhắc việc nào — bấm \"+ Thêm\" để tạo",
            ReminderViewFilter.ByWeek => "Tuần này chưa có nhắc việc — bấm \"+ Thêm\" để tạo",
            _ => "Chưa có nhắc việc — bấm \"+ Thêm\" để tạo lịch nhắc"
        };

        ReminderCountText.Text = items.Count.ToString();
        ReminderCountBadge.Visibility = items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        var (nowHourCanChi, _) = LunarCalendarEngine.GetCurrentHourInfo(DateTime.Now);
        CircleBottomText.Text = items.Count > 0
            ? $"Giờ {nowHourCanChi} · {items.Count} nhắc việc"
            : $"Giờ {nowHourCanChi} · + Nhắc việc";
        CircleRemHeaderText.Text = $"{_selectedDate:dd/MM/yyyy}";
        CircleRemEmptyText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        CircleRemScrollViewer.Visibility = items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        string culturalRemBtnLabel = items.Count > 0 ? $"{items.Count} nhắc việc" : "+ Nhắc việc";
        BlocReminderBtnText.Text = culturalRemBtnLabel;
        ScrollReminderBtnText.Text = culturalRemBtnLabel;
        MoonReminderBtnText.Text = culturalRemBtnLabel;
        CulturalRemHeaderText.Text = RemindersHeaderText.Text;
        CulturalRemEmptyText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        CulturalRemindersList.Visibility = items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_settings.ShapeStyle == WidgetShapeStyle.TearOffBloc)
        {
            BuildBlocWeekStrip(_selectedDate);
        }
        if (CircleMiniCalendarPanel.Visibility == Visibility.Visible)
        {
            BuildCircleMiniCalendar();
        }
        RemindersScrollViewer.Visibility = items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyRemindersText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        // No scrollbar when under 7 reminders; smooth scroll only when 7 or more
        if (items.Count < 7)
        {
            RemindersScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            RemindersScrollViewer.MaxHeight = double.PositiveInfinity;
        }
        else
        {
            RemindersScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            RemindersScrollViewer.MaxHeight = 232;
        }
    }

    private static string FormatWeekHeader(DateTime date)
    {
        var (start, end) = ReminderService.GetWeekBounds(date);
        return $"NHẮC VIỆC TUẦN {start:dd/MM} – {end:dd/MM}";
    }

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
    }

    private void UpdateReminderPreview()
    {
        LunarDate lunar = LunarCalendarEngine.GetLunarDate(_selectedDate);
        string dateLabel = _newReminderCalendarType == ReminderCalendarType.Solar
            ? _newReminderRecurrence switch
            {
                ReminderRecurrence.Monthly => $"Ngày {_selectedDate.Day:00} hằng tháng (DL)",
                ReminderRecurrence.Yearly => $"Ngày {_selectedDate:dd/MM} hằng năm (DL)",
                _ => $"Ngày {_selectedDate:dd/MM/yyyy} (DL)"
            }
            : _newReminderRecurrence switch
            {
                ReminderRecurrence.Monthly => $"Ngày {lunar.Day} hằng tháng (ÂL)",
                ReminderRecurrence.Yearly => $"Ngày {lunar.Day}/{lunar.MonthName} hằng năm (ÂL)",
                _ => $"Ngày {lunar.Day}/{lunar.MonthName}/{lunar.Year} (ÂL)"
            };

        ReminderPreviewText.Text = dateLabel;
    }

    // --- Drag & Drop Positioning ---

    private void WidgetSurface_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left || _settings.IsPositionLocked)
        {
            return;
        }

        if (IsInteractiveDescendant(e.OriginalSource as DependencyObject))
        {
            return;
        }

        try
        {
            e.Handled = true;
            DragMove();

            if (_settings.SnapToScreenEdges)
            {
                var (snappedLeft, snappedTop) = Win32Helper.SnapToNearestScreenEdge(
                    this, Left, Top, ActualWidth, ActualHeight);
                Left = snappedLeft;
                Top = snappedTop;
            }

            SaveWindowPosition();
        }
        catch (InvalidOperationException)
        {
            // Ignore if mouse button was released before DragMove started
        }
    }

    private static bool IsInteractiveDescendant(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is System.Windows.Controls.Primitives.ButtonBase
                or System.Windows.Controls.Primitives.TextBoxBase
                or System.Windows.Controls.Primitives.Selector
                or System.Windows.Controls.Primitives.ScrollBar
                or Slider
                or System.Windows.Controls.Primitives.Thumb)
            {
                return true;
            }
            source = VisualTreeHelper.GetParent(source);
        }
        return false;
    }

    // --- Calendar Navigation Events ---

    private void DayCell_Click(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton { Tag: CalendarDayItem item })
        {
            bool changedMonth = item.SolarDate.Month != _displayedMonth.Month || item.SolarDate.Year != _displayedMonth.Year;
            _selectedDate = item.SolarDate.Date;

            if (changedMonth)
            {
                _displayedMonth = new DateTime(item.SolarDate.Year, item.SolarDate.Month, 1);
                BuildCalendarMonth();
            }

            UpdateSelectedDayDetails(_selectedDate);
        }
    }

    private void DayCell_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is WpfButton { Tag: CalendarDayItem item })
        {
            _selectedDate = item.SolarDate.Date;
            UpdateSelectedDayDetails(_selectedDate);
            if (_settings.IsRemindersCollapsed)
            {
                _settings.IsRemindersCollapsed = false;
                SettingsService.Save(_settings);
                ApplyRemindersCollapsedVisual();
            }
            AddReminderForm.Visibility = Visibility.Visible;
            _editingReminderId = null;
            ReminderSaveButton.Content = "Lưu";
            ResetMainReminderTimeToDefault();
            UpdateReminderFormSelectors();
            ReminderTitleBox.Focus();
            e.Handled = true;
        }
    }

    private void PrevMonth_Click(object sender, RoutedEventArgs e)
    {
        _displayedMonth = _displayedMonth.AddMonths(-1);
        BuildCalendarMonth();
    }

    private void NextMonth_Click(object sender, RoutedEventArgs e)
    {
        _displayedMonth = _displayedMonth.AddMonths(1);
        BuildCalendarMonth();
    }

    private void JumpToSelectedMonthYear_Click(object sender, RoutedEventArgs e)
    {
        int month = MonthSelectCombo.SelectedIndex + 1;
        int year = YearSelectCombo.SelectedItem is int y ? y : _displayedMonth.Year;
        if (month >= 1 && month <= 12 && year >= 1900 && year <= 2100)
        {
            _displayedMonth = new DateTime(year, month, 1);
            BuildCalendarMonth();
        }
    }

    private void PrevDay_Click(object sender, RoutedEventArgs e) => NavigateRelativeDay(-1);
    private void NextDay_Click(object sender, RoutedEventArgs e) => NavigateRelativeDay(1);

    private void NavigateRelativeDay(int deltaDays)
    {
        DateTime next = _selectedDate.AddDays(deltaDays);
        bool changedMonth = next.Month != _displayedMonth.Month || next.Year != _displayedMonth.Year;
        _selectedDate = next;
        _blocProverbExtraOffset = 0;
        if (changedMonth)
        {
            _displayedMonth = new DateTime(next.Year, next.Month, 1);
            BuildCalendarMonth();
        }
        UpdateSelectedDayDetails(_selectedDate);
        if (_settings.ShapeStyle == WidgetShapeStyle.TearOffBloc)
        {
            PlayBlocTearAnimation(deltaDays);
        }
    }

    private void TodayButton_Click(object sender, RoutedEventArgs e) => JumpToToday();

    private void JumpToToday()
    {
        _currentToday = DateTime.Today;
        _selectedDate = _currentToday;
        _displayedMonth = new DateTime(_currentToday.Year, _currentToday.Month, 1);
        _circleMiniMonth = _displayedMonth;
        BuildCalendarMonth();
        UpdateSelectedDayDetails(_selectedDate);
    }

    private void CalendarGrid_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Delta > 0)
            _displayedMonth = _displayedMonth.AddMonths(-1);
        else if (e.Delta < 0)
            _displayedMonth = _displayedMonth.AddMonths(1);
        BuildCalendarMonth();
        e.Handled = true;
    }

    // --- Display Mode, Expand/Collapse Month, Theme & Settings ---

    private void ToggleMonthCard_Click(object sender, RoutedEventArgs e)
    {
        _settings.IsBlocMonthExpanded = !_settings.IsBlocMonthExpanded;
        SettingsService.Save(_settings);
        ApplyDisplayModeLayout();
    }

    private void SetDisplayMode(WidgetDisplayMode mode)
    {
        _settings.DisplayMode = mode;
        // Đầy đủ opens monthly table by default; Gọn & Thời tiết collapse it neatly (still expandable via ▾)
        _settings.IsBlocMonthExpanded = mode == WidgetDisplayMode.FullCalendar;
        SettingsService.Save(_settings);
        ApplySettingsToUi();

        if (ModeUsesWeather(mode, _settings.ShapeStyle) &&
            (_lastWeather is null || (DateTime.Now - _lastWeather.UpdatedAt).TotalMinutes >= 15))
        {
            _ = RefreshWeatherAsync(forceResolveLocation: false);
        }
    }

    public void PreviewSettings(
        WidgetDisplayMode displayMode,
        WidgetTheme theme,
        WidgetLayerMode layerMode,
        double opacity,
        double textOpacity,
        WidgetFrameStyle frameStyle,
        WidgetShapeStyle shapeStyle,
        WidgetFontStyle fontStyle,
        WidgetSizeScale sizeScale,
        bool enableAcrylicBlur,
        bool enableDesktopEffects,
        bool enableCelebrationSound,
        double celebrationVolume,
        bool win11WidgetOnly,
        bool snapEdges,
        WidgetBackgroundMode backgroundMode,
        int fixedBackgroundIndex,
        double backgroundOpacity,
        ReminderAlertPosition alertPosition,
        ReminderViewFilter reminderViewFilter,
        bool showDailyProverb,
        bool doNotDisturbMode)
    {
        bool displayModeChanged = _settings.DisplayMode != displayMode;
        bool switchedToRandom = _settings.BackgroundMode != WidgetBackgroundMode.Random && backgroundMode == WidgetBackgroundMode.Random;

        _settings.DisplayMode = displayMode;
        if (displayModeChanged)
        {
            _settings.IsBlocMonthExpanded = displayMode == WidgetDisplayMode.FullCalendar;
        }

        _settings.ShowDailyProverb = showDailyProverb;
        _settings.DoNotDisturbMode = doNotDisturbMode;

        _settings.Theme = theme;
        _settings.Win11WidgetOnlyMode = win11WidgetOnly;
        _settings.LayerMode = _settings.Win11WidgetOnlyMode ? WidgetLayerMode.DesktopBottom : layerMode;
        _settings.Opacity = Math.Clamp(opacity, 0.0, 1.0);
        _settings.TextOpacity = Math.Clamp(textOpacity, 0.25, 1.0);
        _settings.FrameStyle = frameStyle;
        _settings.ShapeStyle = shapeStyle;
        _settings.FontStyle = fontStyle;
        _settings.SizeScale = sizeScale;
        _settings.EnableAcrylicBlur = enableAcrylicBlur;
        _settings.EnableDesktopCelebrationEffects = enableDesktopEffects;
        _settings.EnableCelebrationSound = enableCelebrationSound;
        _settings.CelebrationVolume = Math.Clamp(celebrationVolume, 0.10, 1.0);
        _celebrationOverlay?.UpdateSoundVolume(_settings.CelebrationVolume);
        _settings.SnapToScreenEdges = snapEdges;
        _settings.BackgroundMode = backgroundMode;
        _settings.FixedBackgroundIndex = Math.Clamp(fixedBackgroundIndex, 1, BackgroundService.TotalCount);
        _settings.BackgroundOpacity = Math.Clamp(backgroundOpacity, 0.15, 0.85);
        _settings.ReminderAlertPosition = alertPosition;
        _settings.ReminderViewFilter = reminderViewFilter;

        if (switchedToRandom)
        {
            _activeBackgroundIndex = BackgroundService.PickRandomIndex(_activeBackgroundIndex);
        }
        else if (backgroundMode == WidgetBackgroundMode.Fixed)
        {
            _activeBackgroundIndex = _settings.FixedBackgroundIndex;
        }

        if (!_isSettingsPreviewActive)
        {
            ApplyLayerMode();
        }
        ApplySettingsToUi(syncSettingsWindow: false, animateBgFade: true);
        UpdateSelectedDayDetails(_selectedDate);
        UpdateReminderFormSelectors();

        if (ModeUsesWeather(_settings.DisplayMode, _settings.ShapeStyle) &&
            (_lastWeather is null || (DateTime.Now - _lastWeather.UpdatedAt).TotalMinutes >= 15))
        {
            _ = RefreshWeatherAsync(forceResolveLocation: false);
        }
    }

    public int ShuffleBackgroundPreview()
    {
        _settings.BackgroundMode = WidgetBackgroundMode.Random;
        _activeBackgroundIndex = BackgroundService.PickRandomIndex(_activeBackgroundIndex);
        ApplyBackgroundVisual(animateFade: true);
        return _activeBackgroundIndex;
    }

    public void PreviewWeatherCity(string cityText)
    {
        _settings.WeatherCity = cityText;
        _settings.WeatherLatitude = null;
        _settings.WeatherLongitude = null;
        _settings.WeatherResolvedLocation = null;
        _lastWeather = null;
        _ = RefreshWeatherAsync(forceResolveLocation: true);
    }

    public void PreviewDetectCurrentLocation()
    {
        _ = DetectCurrentLocationAsync();
    }

    public void CommitSettings(
        WidgetDisplayMode displayMode,
        WidgetTheme theme,
        WidgetLayerMode layerMode,
        double opacity,
        double textOpacity,
        WidgetFrameStyle frameStyle,
        WidgetShapeStyle shapeStyle,
        WidgetFontStyle fontStyle,
        WidgetSizeScale sizeScale,
        bool enableAcrylicBlur,
        bool enableDesktopEffects,
        bool enableCelebrationSound,
        double celebrationVolume,
        bool win11WidgetOnly,
        bool snapEdges,
        bool startWithWindows,
        string weatherCity,
        WidgetBackgroundMode backgroundMode,
        int fixedBackgroundIndex,
        double backgroundOpacity,
        ReminderAlertPosition alertPosition,
        ReminderViewFilter reminderViewFilter,
        string customRemindersFolder,
        bool autoOpenGoogleCalendarOnAdd,
        bool showDailyProverb,
        bool doNotDisturbMode)
    {
        bool displayModeChanged = _settings.DisplayMode != displayMode;
        bool cityChanged = !string.Equals(_settings.WeatherCity ?? string.Empty, weatherCity, StringComparison.OrdinalIgnoreCase);
        bool folderChanged = !string.Equals(_settings.CustomRemindersFolder ?? string.Empty, customRemindersFolder ?? string.Empty, StringComparison.OrdinalIgnoreCase);

        _settings.DisplayMode = displayMode;
        if (displayModeChanged)
        {
            _settings.IsBlocMonthExpanded = displayMode == WidgetDisplayMode.FullCalendar;
        }

        _settings.ShowDailyProverb = showDailyProverb;
        _settings.DoNotDisturbMode = doNotDisturbMode;

        _settings.Theme = theme;
        _settings.Win11WidgetOnlyMode = win11WidgetOnly;
        _settings.LayerMode = _settings.Win11WidgetOnlyMode ? WidgetLayerMode.DesktopBottom : layerMode;
        _settings.Opacity = Math.Clamp(opacity, 0.0, 1.0);
        _settings.TextOpacity = Math.Clamp(textOpacity, 0.25, 1.0);
        _settings.FrameStyle = frameStyle;
        _settings.ShapeStyle = shapeStyle;
        _settings.FontStyle = fontStyle;
        _settings.SizeScale = sizeScale;
        _settings.EnableAcrylicBlur = enableAcrylicBlur;
        _settings.EnableDesktopCelebrationEffects = enableDesktopEffects;
        _settings.EnableCelebrationSound = enableCelebrationSound;
        _settings.CelebrationVolume = Math.Clamp(celebrationVolume, 0.10, 1.0);
        _celebrationOverlay?.UpdateSoundVolume(_settings.CelebrationVolume);
        _settings.SnapToScreenEdges = snapEdges;
        _settings.BackgroundMode = backgroundMode;
        _settings.FixedBackgroundIndex = Math.Clamp(fixedBackgroundIndex, 1, BackgroundService.TotalCount);
        _settings.BackgroundOpacity = Math.Clamp(backgroundOpacity, 0.15, 0.85);
        _settings.ReminderAlertPosition = alertPosition;
        _settings.ReminderViewFilter = reminderViewFilter;
        _settings.CustomRemindersFolder = (customRemindersFolder ?? string.Empty).Trim();
        _settings.AutoOpenGoogleCalendarOnAdd = autoOpenGoogleCalendarOnAdd;

        if (folderChanged)
        {
            _reminderService.SwitchStorageFolder(_settings.CustomRemindersFolder);
            BuildCalendarMonth();
        }

        if (startWithWindows || _settings.StartWithWindows != startWithWindows)
        {
            SettingsService.SetStartupEnabled(startWithWindows);
            _settings.StartWithWindows = startWithWindows && SettingsService.IsStartupEnabled();
        }

        if (cityChanged)
        {
            _settings.WeatherCity = weatherCity;
            _settings.WeatherLatitude = null;
            _settings.WeatherLongitude = null;
            _settings.WeatherResolvedLocation = null;
            _lastWeather = null;
        }

        SettingsService.Save(_settings);
        ApplyLayerMode();
        ApplySettingsToUi(syncSettingsWindow: false);
        UpdateSelectedDayDetails(_selectedDate);
        UpdateReminderFormSelectors();

        if (ModeUsesWeather(_settings.DisplayMode, _settings.ShapeStyle) &&
            (cityChanged || _lastWeather is null || (DateTime.Now - _lastWeather.UpdatedAt).TotalMinutes >= 15))
        {
            _ = RefreshWeatherAsync(forceResolveLocation: cityChanged);
        }
    }

    public void RestoreSettingsSnapshot(AppSettings snapshot, int originalBgIndex)
    {
        _settings.DisplayMode = snapshot.DisplayMode;
        _settings.IsBlocMonthExpanded = snapshot.IsBlocMonthExpanded;
        _settings.Theme = snapshot.Theme;
        _settings.Win11WidgetOnlyMode = snapshot.Win11WidgetOnlyMode;
        _settings.LayerMode = snapshot.LayerMode;
        _settings.Opacity = snapshot.Opacity;
        _settings.TextOpacity = snapshot.TextOpacity;
        _settings.FrameStyle = snapshot.FrameStyle;
        _settings.ShapeStyle = snapshot.ShapeStyle;
        _settings.ShowDailyProverb = snapshot.ShowDailyProverb;
        _settings.DoNotDisturbMode = snapshot.DoNotDisturbMode;
        _settings.FontStyle = snapshot.FontStyle;
        _settings.SizeScale = snapshot.SizeScale;
        _settings.EnableAcrylicBlur = snapshot.EnableAcrylicBlur;
        _settings.EnableDesktopCelebrationEffects = snapshot.EnableDesktopCelebrationEffects;
        _settings.EnableCelebrationSound = snapshot.EnableCelebrationSound;
        _settings.CelebrationVolume = Math.Clamp(snapshot.CelebrationVolume, 0.10, 1.0);
        _celebrationOverlay?.UpdateSoundVolume(_settings.CelebrationVolume);
        _settings.SnapToScreenEdges = snapshot.SnapToScreenEdges;
        _settings.StartWithWindows = snapshot.StartWithWindows;
        _settings.WeatherCity = snapshot.WeatherCity;
        _settings.WeatherLatitude = snapshot.WeatherLatitude;
        _settings.WeatherLongitude = snapshot.WeatherLongitude;
        _settings.WeatherResolvedLocation = snapshot.WeatherResolvedLocation;
        _settings.BackgroundMode = snapshot.BackgroundMode;
        _settings.FixedBackgroundIndex = snapshot.FixedBackgroundIndex;
        _settings.BackgroundOpacity = snapshot.BackgroundOpacity;
        _settings.ReminderAlertPosition = snapshot.ReminderAlertPosition;
        _settings.ReminderViewFilter = snapshot.ReminderViewFilter;
        _settings.CustomRemindersFolder = snapshot.CustomRemindersFolder;
        _settings.AutoOpenGoogleCalendarOnAdd = snapshot.AutoOpenGoogleCalendarOnAdd;
        _activeBackgroundIndex = originalBgIndex;

        SettingsService.Save(_settings);
        ApplyLayerMode();
        ApplySettingsToUi(syncSettingsWindow: false);
        UpdateSelectedDayDetails(_selectedDate);
        UpdateReminderFormSelectors();

        if (ModeUsesWeather(_settings.DisplayMode, _settings.ShapeStyle))
        {
            _ = RefreshWeatherAsync(forceResolveLocation: false);
        }

        // Trim one-time startup XAML/JIT working-set pages once UI has settled
        _ = Task.Delay(2500).ContinueWith(_ => Dispatcher.BeginInvoke(Win32Helper.TrimWorkingSet));

        // When auto-launched at Windows logon, Explorer's Progman/WorkerW shell may finish initializing
        // a couple of seconds after logon; re-apply desktop layer once to ensure widget stays visible!
        if (_settings.Win11WidgetOnlyMode || _settings.LayerMode == WidgetLayerMode.DesktopBottom)
        {
            _ = Task.Delay(3200).ContinueWith(_ => Dispatcher.BeginInvoke(() =>
            {
                if (IsVisible && !_isSettingsPreviewActive) ApplyLayerMode();
            }));
        }
    }

    public void ResetPositionFromSettings() => ResetToDefaultPosition();

    private void RefreshWeather_Click(object sender, RoutedEventArgs e)
    {
        _ = RefreshWeatherAsync(forceResolveLocation: false);
    }

    private async void DetectCurrentLocation_Click(object sender, RoutedEventArgs e)
    {
        await DetectCurrentLocationAsync();
    }

    private async Task DetectCurrentLocationAsync()
    {
        if (!ModeUsesWeather(_settings.DisplayMode, _settings.ShapeStyle))
        {
            SetDisplayMode(WidgetDisplayMode.ClockRemindersAndWeather);
        }

        string previousLocationText = WeatherLocationText.Text;
        WeatherLocationText.Text = "Đang dò vị trí hiện tại...";

        try
        {
            var detected = await WeatherService.DetectCurrentLocationAsync();
            if (!detected.HasValue)
            {
                WeatherLocationText.Text = previousLocationText;
                System.Windows.MessageBox.Show(
                    "Không thể xác định vị trí tự động (máy không có GPS/Wi-Fi hoặc không có mạng).\nHãy nhập trực tiếp phường/xã/tỉnh vào ô Địa điểm trong Cài đặt (⚙).",
                    "Định vị thời tiết",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            if (detected.Value.IsApproximateIp && !string.IsNullOrWhiteSpace(_settings.WeatherCity))
            {
                var choice = System.Windows.MessageBox.Show(
                    $"Máy tính này đang không có định vị Windows Location, nên định vị tự động chỉ lấy được theo IP nhà mạng: \"{detected.Value.LocationName}\".\n\n" +
                    $"• Bấm [No] để GIỮ vị trí đang dùng: \"{_settings.WeatherResolvedLocation ?? _settings.WeatherCity}\"\n" +
                    $"• Bấm [Yes] nếu bạn vẫn muốn chuyển sang \"{detected.Value.LocationName}\"",
                    "Định vị theo IP có thể bị lệch",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information,
                    MessageBoxResult.No);

                if (choice != MessageBoxResult.Yes)
                {
                    WeatherLocationText.Text = previousLocationText;
                    OpenSettingsWindow();
                    _settingsWindow?.FocusWeatherInput();
                    return;
                }
            }

            _settings.WeatherCity = string.Empty;
            _settings.WeatherLatitude = detected.Value.Lat;
            _settings.WeatherLongitude = detected.Value.Lon;
            _settings.WeatherResolvedLocation = detected.Value.LocationName;
            _lastWeather = null;
            SettingsService.Save(_settings);
            _settingsWindow?.UpdateResolvedLocationStatus(_settings.WeatherResolvedLocation);

            await RefreshWeatherAsync(forceResolveLocation: false);
        }
        catch
        {
            WeatherLocationText.Text = previousLocationText;
        }
    }

    private void LockButton_Click(object sender, RoutedEventArgs e) => ToggleLockPosition();

    private void ToggleLockPosition()
    {
        _settings.IsPositionLocked = !_settings.IsPositionLocked;
        SettingsService.Save(_settings);
        ApplySettingsToUi();
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e) => OpenSettingsWindow();

    private void OpenSettingsWindow()
    {
        if (!IsVisible) ShowWidget();

        if (_settingsWindow is { IsLoaded: true })
        {
            _settingsWindow.SyncFromSettings(_settings);
            _settingsWindow.PositionBesideHost();
            if (_settingsWindow.WindowState == WindowState.Minimized)
            {
                _settingsWindow.WindowState = WindowState.Normal;
            }
            _settingsWindow.Activate();
            return;
        }

        _isSettingsPreviewActive = true;
        ApplyLayerMode();

        _settingsWindow = new SettingsWindow(this)
        {
            FontFamily = FontFamily
        };
        _settingsWindow.Closed += (_, _) =>
        {
            _settingsWindow = null;
            _isSettingsPreviewActive = false;
            ApplyLayerMode();
            // Re-apply once after Windows finishes restoring focus to Desktop/previous window (~60ms)
            _ = Task.Delay(60).ContinueWith(_ => Dispatcher.BeginInvoke(() =>
            {
                if (!_isSettingsPreviewActive && IsVisible)
                {
                    ApplyLayerMode();
                }
            }));
            Dispatcher.BeginInvoke(Win32Helper.TrimWorkingSet);
        };
        _settingsWindow.Show();
        _settingsWindow.PositionBesideHost();
        _settingsWindow.Activate();
    }

    private void HideButton_Click(object sender, RoutedEventArgs e)
    {
        FestiveCornerMotifsHost.BeginAnimation(OpacityProperty, null);
        Hide();
        _trayService.SyncState(_settings, isVisible: false);
        Win32Helper.TrimWorkingSet();
    }

    private void ToggleWidgetVisibility()
    {
        if (IsVisible)
        {
            FestiveCornerMotifsHost.BeginAnimation(OpacityProperty, null);
            Hide();
            _trayService.SyncState(_settings, isVisible: false);
            Win32Helper.TrimWorkingSet();
        }
        else
        {
            ShowWidget();
        }
    }

    private void ShowWidget()
    {
        Show();
        ApplyLayerMode();
        UpdateSelectedDayDetails(_selectedDate);
        _trayService.SyncState(_settings, isVisible: true);
    }

    private void SetTheme(WidgetTheme theme)
    {
        _settings.Theme = theme;
        SettingsService.Save(_settings);
        ApplySettingsToUi();
        UpdateSelectedDayDetails(_selectedDate);
        UpdateReminderFormSelectors();
    }

    private void SetLayerMode(WidgetLayerMode mode)
    {
        _settings.LayerMode = mode;
        if (mode != WidgetLayerMode.DesktopBottom && _settings.Win11WidgetOnlyMode)
        {
            _settings.Win11WidgetOnlyMode = false;
        }
        SettingsService.Save(_settings);
        ApplyLayerMode();
        ApplySettingsToUi();
    }

    private void SetWin11WidgetOnlyMode(bool enable)
    {
        _settings.Win11WidgetOnlyMode = enable;
        if (enable)
        {
            _settings.LayerMode = WidgetLayerMode.DesktopBottom;
        }
        SettingsService.Save(_settings);
        ApplyLayerMode();
        ApplySettingsToUi();
    }

    private void SetOpacity(double opacity)
    {
        _settings.Opacity = Math.Clamp(opacity, 0.0, 1.0);
        SettingsService.Save(_settings);
        ApplySettingsToUi();
    }

    public void SetAutoCheckUpdates(bool enable)
    {
        _settings.AutoCheckUpdates = enable;
        SettingsService.Save(_settings);
    }

    public async Task<(bool Success, bool HasUpdate, string Message)> CheckForUpdatesAsync(bool manualTrigger)
    {
        if (!manualTrigger && (!_settings.AutoCheckUpdates || _settings.DoNotDisturbMode))
        {
            return (true, false, string.Empty);
        }

        _lastAutoUpdateCheckUtc = DateTime.UtcNow;
        bool isMsix = SettingsService.TryGetCurrentPackageFamilyName(out string pfn);
        var (ok, update, msg) = await UpdateService.CheckForUpdateAsync(
            isWindowsMsix: isMsix,
            msixPackageFamilyName: isMsix ? pfn : null);

        if (!ok || update is null)
        {
            if (manualTrigger && _settingsWindow is null)
            {
                System.Windows.MessageBox.Show(
                    msg,
                    "Kiểm tra cập nhật · Âm Lịch Việt Nam",
                    MessageBoxButton.OK,
                    ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            return (ok, false, msg);
        }

        if (!manualTrigger &&
            string.Equals(_settings.SkippedUpdateVersion, update.TagName, StringComparison.OrdinalIgnoreCase))
        {
            return (true, false, $"Đã bỏ qua phiên bản {update.TagName}.");
        }

        Dispatcher.Invoke(() => ShowUpdatePromptWindow(update));
        return (true, true, msg);
    }

    private void ShowUpdatePromptWindow(AppUpdateInfo update)
    {
        if (_updatePromptWindow is { IsLoaded: true })
        {
            _updatePromptWindow.Activate();
            return;
        }

        _updatePromptWindow = new UpdatePromptWindow(
            update,
            onSkipVersion: skippedTag =>
            {
                _settings.SkippedUpdateVersion = skippedTag;
                SettingsService.Save(_settings);
            },
            onRequestRestartExit: ExitApplication)
        {
            FontFamily = FontFamily
        };
        _updatePromptWindow.Closed += (_, _) => _updatePromptWindow = null;
        _updatePromptWindow.Show();
        _updatePromptWindow.Activate();
    }

    private void MenuCheckUpdates_Click(object sender, RoutedEventArgs e) =>
        _ = CheckForUpdatesAsync(manualTrigger: true);

    private void SetStartup(bool enable)
    {
        SettingsService.SetStartupEnabled(enable);
        _settings.StartWithWindows = enable && SettingsService.IsStartupEnabled();
        SettingsService.Save(_settings);
        ApplySettingsToUi();
    }

    // --- Monthly Reminders UI Handlers ---

    private void ToggleAddReminder_Click(object sender, RoutedEventArgs e)
    {
        if (_settings.IsRemindersCollapsed)
        {
            _settings.IsRemindersCollapsed = false;
            SettingsService.Save(_settings);
            ApplyRemindersCollapsedVisual();
            AddReminderForm.Visibility = Visibility.Visible;
            ResetMainReminderTimeToDefault();
            UpdateReminderFormSelectors();
            ReminderTitleBox.Focus();
            return;
        }

        bool opening = AddReminderForm.Visibility != Visibility.Visible;
        AddReminderForm.Visibility = opening ? Visibility.Visible : Visibility.Collapsed;
        if (opening)
        {
            _editingReminderId = null;
            ReminderSaveButton.Content = "Lưu";
            ResetMainReminderTimeToDefault();
            ReminderErrorText.Visibility = Visibility.Collapsed;
            UpdateReminderFormSelectors();
            ReminderTitleBox.Focus();
        }
        else
        {
            _editingReminderId = null;
            ReminderSaveButton.Content = "Lưu";
            ReminderErrorText.Visibility = Visibility.Collapsed;
        }
    }

    private void CancelAddReminder_Click(object sender, RoutedEventArgs e)
    {
        _editingReminderId = null;
        ReminderSaveButton.Content = "Lưu";
        ReminderErrorText.Visibility = Visibility.Collapsed;
        AddReminderForm.Visibility = Visibility.Collapsed;
        ReminderTitleBox.Clear();
        ResetMainReminderTimeToDefault();
    }

    private void EditReminder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not WpfButton { Tag: ReminderItem item }) return;

        if (_settings.IsRemindersCollapsed)
        {
            _settings.IsRemindersCollapsed = false;
            SettingsService.Save(_settings);
            ApplyRemindersCollapsedVisual();
        }

        _editingReminderId = item.Id;
        _newReminderCalendarType = item.CalendarType;
        _newReminderRecurrence = item.Recurrence;
        ReminderTitleBox.Text = item.Title;
        if (!string.IsNullOrWhiteSpace(item.RemindTime) && ReminderService.TryParseTime(item.RemindTime, out TimeSpan parsedEdit))
        {
            ReminderHourCombo.Text = $"{parsedEdit.Hours:00}";
            ReminderMinuteCombo.Text = $"{parsedEdit.Minutes:00}";
        }
        else
        {
            ReminderHourCombo.Text = AllDayHourLabel;
            ReminderMinuteCombo.Text = "00";
        }
        ReminderSaveButton.Content = "Cập nhật";
        ReminderErrorText.Visibility = Visibility.Collapsed;
        AddReminderForm.Visibility = Visibility.Visible;
        UpdateReminderFormSelectors();
        ReminderTitleBox.Focus();
        ReminderTitleBox.CaretIndex = ReminderTitleBox.Text.Length;
    }

    private void ReminderTitleBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ReminderTitlePlaceholder.Visibility = string.IsNullOrEmpty(ReminderTitleBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void ReminderTitleBox_KeyDown(object sender, WpfKeyEventArgs e)
    {
        if (e.Key == WpfKey.Enter)
        {
            SaveReminder_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == WpfKey.Escape)
        {
            CancelAddReminder_Click(sender, e);
            e.Handled = true;
        }
    }

    private void RemSolarBtn_Click(object sender, RoutedEventArgs e)
    {
        _newReminderCalendarType = ReminderCalendarType.Solar;
        UpdateReminderFormSelectors();
    }

    private void RemLunarBtn_Click(object sender, RoutedEventArgs e)
    {
        _newReminderCalendarType = ReminderCalendarType.Lunar;
        UpdateReminderFormSelectors();
    }

    private void RecNoneBtn_Click(object sender, RoutedEventArgs e)
    {
        _newReminderRecurrence = ReminderRecurrence.None;
        UpdateReminderFormSelectors();
    }

    private void RecMonthlyBtn_Click(object sender, RoutedEventArgs e)
    {
        _newReminderRecurrence = ReminderRecurrence.Monthly;
        UpdateReminderFormSelectors();
    }

    private void RecYearlyBtn_Click(object sender, RoutedEventArgs e)
    {
        _newReminderRecurrence = ReminderRecurrence.Yearly;
        UpdateReminderFormSelectors();
    }

    private void SaveReminder_Click(object sender, RoutedEventArgs e)
    {
        ReminderErrorText.Visibility = Visibility.Collapsed;

        string title = ReminderTitleBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            ReminderErrorText.Text = "Vui lòng nhập nội dung nhắc việc.";
            ReminderErrorText.Visibility = Visibility.Visible;
            ReminderTitleBox.Focus();
            return;
        }

        if (!TryReadHourMinuteCombos(ReminderHourCombo, ReminderMinuteCombo, out string? timeText))
        {
            ReminderErrorText.Text = "Giờ (00–23) hoặc Phút (00–59) chưa hợp lệ.";
            ReminderErrorText.Visibility = Visibility.Visible;
            ReminderHourCombo.Focus();
            return;
        }

        LunarDate lunar = LunarCalendarEngine.GetLunarDate(_selectedDate);
        int year = _newReminderCalendarType == ReminderCalendarType.Solar ? _selectedDate.Year : lunar.Year;
        int month = _newReminderCalendarType == ReminderCalendarType.Solar ? _selectedDate.Month : lunar.Month;
        int day = _newReminderCalendarType == ReminderCalendarType.Solar ? _selectedDate.Day : lunar.Day;
        bool isLeapMonth = _newReminderCalendarType == ReminderCalendarType.Lunar && lunar.IsLeapMonth;

        var probeItem = new ReminderItem
        {
            Title = title,
            CalendarType = _newReminderCalendarType,
            Recurrence = _newReminderRecurrence,
            Year = year,
            Month = month,
            Day = day,
            IsLeapMonth = isLeapMonth,
            RemindTime = timeText
        };

        DateTime now = DateTime.Now;
        var todayLunar = LunarCalendarEngine.GetLunarDate(now.Date);
        string? suppressedNotifiedDate = ReminderService.ShouldSuppressImmediateAlertOnCreate(probeItem, now, todayLunar)
            ? now.ToString("yyyy-MM-dd")
            : null;
        probeItem.LastNotifiedDate = suppressedNotifiedDate;

        bool wasEditing = !string.IsNullOrEmpty(_editingReminderId);
        if (wasEditing)
        {
            _reminderService.Update(
                _editingReminderId!,
                title,
                _newReminderCalendarType,
                _newReminderRecurrence,
                year,
                month,
                day,
                isLeapMonth,
                timeText,
                suppressedNotifiedDate);
        }
        else
        {
            _reminderService.Add(probeItem);
        }

        _editingReminderId = null;
        ReminderSaveButton.Content = "Lưu";
        ReminderErrorText.Visibility = Visibility.Collapsed;
        ReminderTitleBox.Clear();
        ResetMainReminderTimeToDefault();
        AddReminderForm.Visibility = Visibility.Collapsed;

        BuildCalendarMonth();
        UpdateSelectedDayDetails(_selectedDate);

        if (!wasEditing && _settings.AutoOpenGoogleCalendarOnAdd)
        {
            CloudSyncHelper.OpenInGoogleCalendar(probeItem);
        }
    }

    private void OpenInGoogleCalendar_Click(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton { Tag: ReminderItem item })
        {
            CloudSyncHelper.OpenInGoogleCalendar(item);
        }
    }

    private void ReminderCompleted_Click(object sender, RoutedEventArgs e)
    {
        if (sender is WpfCheckBox { Tag: ReminderItem item } cb)
        {
            _reminderService.SetCompleted(item.Id, cb.IsChecked == true);
            RefreshSelectedDayReminders();
        }
    }

    private void DeleteReminder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton { Tag: ReminderItem item })
        {
            _reminderService.Delete(item.Id);
            BuildCalendarMonth();
            UpdateSelectedDayDetails(_selectedDate);
        }
    }

    // --- Circular Medallion Quick Reminder & In-Circle Date Picker Handlers ---

    private void CircleToggleReminders_Click(object sender, RoutedEventArgs e)
    {
        bool opening = CircleReminderOverlay.Visibility != Visibility.Visible;
        CircleReminderOverlay.Visibility = opening ? Visibility.Visible : Visibility.Collapsed;
        // Keep CircleClockHandsCanvas (Roman numerals + live hands) visible behind reminders, hide only main big numbers!
        CircleMainFacePanel.Visibility = opening ? Visibility.Collapsed : Visibility.Visible;
        CircleRemErrorText.Visibility = Visibility.Collapsed;
        SetCircleMiniCalendarOpen(false);
        if (opening)
        {
            _circleEditingReminderId = null;
            CircleRemSaveBtn.Content = "Lưu";
            _circleMiniMonth = new DateTime(_selectedDate.Year, _selectedDate.Month, 1);
            CircleRemHeaderText.Text = $"{_selectedDate:dd/MM/yyyy}";
            ResetCircleReminderTimeToDefault();
            CircleRemTitleBox.Focus();
        }
    }

    private void CircleCloseReminders_Click(object sender, RoutedEventArgs e)
    {
        _circleEditingReminderId = null;
        CircleRemSaveBtn.Content = "Lưu";
        SetCircleMiniCalendarOpen(false);
        CircleReminderOverlay.Visibility = Visibility.Collapsed;
        CircleMainFacePanel.Visibility = Visibility.Visible;
        CircleRemErrorText.Visibility = Visibility.Collapsed;
    }

    private void CircleEditReminder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not WpfButton { Tag: ReminderItem item }) return;
        _circleEditingReminderId = item.Id;
        _circleRemCalType = item.CalendarType;
        _circleRemRecurrence = item.Recurrence;
        CircleRemCalToggleBtn.Content = _circleRemCalType == ReminderCalendarType.Solar ? "Dương" : "Âm";
        CircleRemRecToggleBtn.Content = _circleRemRecurrence switch
        {
            ReminderRecurrence.Monthly => "Tháng",
            ReminderRecurrence.Yearly => "Năm",
            _ => "1 lần"
        };
        CircleRemTitleBox.Text = item.Title;
        if (!string.IsNullOrWhiteSpace(item.RemindTime) && ReminderService.TryParseTime(item.RemindTime, out TimeSpan parsedEdit))
        {
            CircleRemHourCombo.Text = $"{parsedEdit.Hours:00}";
            CircleRemMinuteCombo.Text = $"{parsedEdit.Minutes:00}";
        }
        else
        {
            CircleRemHourCombo.Text = AllDayHourLabel;
            CircleRemMinuteCombo.Text = "00";
        }
        CircleRemSaveBtn.Content = "Sửa";
        CircleRemErrorText.Visibility = Visibility.Collapsed;
        SetCircleMiniCalendarOpen(false);
        CircleRemTitleBox.Focus();
        CircleRemTitleBox.CaretIndex = CircleRemTitleBox.Text.Length;
    }

    private void SetCircleMiniCalendarOpen(bool open)
    {
        CircleMiniCalendarPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        CircleRemAddPanel.Visibility = open ? Visibility.Collapsed : Visibility.Visible;
        CircleRemListContainer.Visibility = open ? Visibility.Collapsed : Visibility.Visible;
        if (open)
        {
            _circleMiniMonth = new DateTime(_selectedDate.Year, _selectedDate.Month, 1);
            BuildCircleMiniCalendar();
        }
    }

    private void CircleToggleMiniCal_Click(object sender, RoutedEventArgs e) =>
        SetCircleMiniCalendarOpen(CircleMiniCalendarPanel.Visibility != Visibility.Visible);

    private void CircleRemPrevDay_Click(object sender, RoutedEventArgs e)
    {
        NavigateRelativeDay(-1);
        _circleMiniMonth = new DateTime(_selectedDate.Year, _selectedDate.Month, 1);
    }

    private void CircleRemNextDay_Click(object sender, RoutedEventArgs e)
    {
        NavigateRelativeDay(1);
        _circleMiniMonth = new DateTime(_selectedDate.Year, _selectedDate.Month, 1);
    }

    private void CircleMiniPrevMonth_Click(object sender, RoutedEventArgs e)
    {
        _circleMiniMonth = _circleMiniMonth.AddMonths(-1);
        BuildCircleMiniCalendar();
    }

    private void CircleMiniNextMonth_Click(object sender, RoutedEventArgs e)
    {
        _circleMiniMonth = _circleMiniMonth.AddMonths(1);
        BuildCircleMiniCalendar();
    }

    private void CircleMiniToday_Click(object sender, RoutedEventArgs e)
    {
        JumpToToday();
        SetCircleMiniCalendarOpen(false);
        CircleRemTitleBox.Focus();
    }

    private void BuildCircleMiniCalendar()
    {
        CircleMiniDaysGrid.Children.Clear();
        CircleMiniMonthTitle.Text = $"Thg {_circleMiniMonth.Month} / {_circleMiniMonth.Year}";

        DateTime first = new(_circleMiniMonth.Year, _circleMiniMonth.Month, 1);
        int offset = ((int)first.DayOfWeek + 6) % 7;
        DateTime start = first.AddDays(-offset);

        var primaryBrush = GetWidgetBrush("TextPrimaryBrush");
        var mutedBrush = GetWidgetBrush("TextMutedBrush");
        var sundayBrush = GetWidgetBrush("SundayBrush");
        var accentGoldBrush = GetWidgetBrush("AccentGoldBrush");
        var selectedBg = GetWidgetBrush("CellSelectedBrush");
        var todayBg = GetWidgetBrush("TodayCellBgBrush");

        for (int i = 0; i < 42; i++)
        {
            DateTime d = start.AddDays(i);
            bool inMonth = d.Month == _circleMiniMonth.Month && d.Year == _circleMiniMonth.Year;
            bool isToday = d.Date == _currentToday.Date;
            bool isSelected = d.Date == _selectedDate.Date;
            LunarDate lunar = LunarCalendarEngine.GetLunarDate(d);
            bool hasRem = _reminderService.GetRemindersForDate(d, lunar).Count > 0;

            var cellPanel = new Grid();
            cellPanel.Children.Add(new TextBlock
            {
                Text = d.Day.ToString(),
                FontSize = 9.5,
                FontWeight = (isToday || isSelected) ? FontWeights.Bold : FontWeights.SemiBold,
                Foreground = !inMonth ? mutedBrush : (d.DayOfWeek == DayOfWeek.Sunday ? sundayBrush : primaryBrush),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });

            if (hasRem)
            {
                cellPanel.Children.Add(new System.Windows.Shapes.Ellipse
                {
                    Width = 3.8,
                    Height = 3.8,
                    Fill = accentGoldBrush,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, 0, 1)
                });
            }

            var btn = new WpfButton
            {
                Content = cellPanel,
                Tag = d,
                Margin = new Thickness(1),
                Padding = new Thickness(0),
                Background = isToday ? todayBg : (isSelected ? selectedBg : System.Windows.Media.Brushes.Transparent),
                BorderBrush = (isToday || isSelected) ? accentGoldBrush : System.Windows.Media.Brushes.Transparent,
                BorderThickness = new Thickness((isToday || isSelected) ? 1.1 : 0),
                Cursor = WpfCursors.Hand,
                FocusVisualStyle = null,
                ToolTip = $"{d:dd/MM/yyyy} (ÂL {lunar.Day}/{lunar.MonthName})"
            };
            btn.Click += CircleMiniDay_Click;
            CircleMiniDaysGrid.Children.Add(btn);
        }
    }

    private void CircleMiniDay_Click(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton { Tag: DateTime picked })
        {
            _selectedDate = picked.Date;
            _displayedMonth = new DateTime(picked.Year, picked.Month, 1);
            BuildCalendarMonth();
            UpdateSelectedDayDetails(_selectedDate);
            SetCircleMiniCalendarOpen(false);
            CircleRemTitleBox.Focus();
        }
    }

    private void CircleRemCalToggle_Click(object sender, RoutedEventArgs e)
    {
        _circleRemCalType = _circleRemCalType == ReminderCalendarType.Solar
            ? ReminderCalendarType.Lunar
            : ReminderCalendarType.Solar;
        CircleRemCalToggleBtn.Content = _circleRemCalType == ReminderCalendarType.Solar ? "Dương" : "Âm";
    }

    private void CircleRemRecToggle_Click(object sender, RoutedEventArgs e)
    {
        _circleRemRecurrence = _circleRemRecurrence switch
        {
            ReminderRecurrence.None => ReminderRecurrence.Monthly,
            ReminderRecurrence.Monthly => ReminderRecurrence.Yearly,
            _ => ReminderRecurrence.None
        };
        CircleRemRecToggleBtn.Content = _circleRemRecurrence switch
        {
            ReminderRecurrence.Monthly => "Tháng",
            ReminderRecurrence.Yearly => "Năm",
            _ => "1 lần"
        };
    }

    private void CircleRemTitleBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        CircleRemTitlePlaceholder.Visibility = string.IsNullOrEmpty(CircleRemTitleBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void CircleRemTitleBox_KeyDown(object sender, WpfKeyEventArgs e)
    {
        if (e.Key == WpfKey.Enter)
        {
            CircleSaveReminder_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == WpfKey.Escape)
        {
            CircleCloseReminders_Click(sender, e);
            e.Handled = true;
        }
    }

    private void CircleSaveReminder_Click(object sender, RoutedEventArgs e)
    {
        CircleRemErrorText.Visibility = Visibility.Collapsed;
        string title = CircleRemTitleBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            CircleRemErrorText.Text = "Vui lòng nhập nội dung nhắc việc.";
            CircleRemErrorText.Visibility = Visibility.Visible;
            CircleRemTitleBox.Focus();
            return;
        }

        if (!TryReadHourMinuteCombos(CircleRemHourCombo, CircleRemMinuteCombo, out string? timeText))
        {
            CircleRemErrorText.Text = "Giờ (00–23) hoặc Phút (00–59) chưa hợp lệ.";
            CircleRemErrorText.Visibility = Visibility.Visible;
            CircleRemHourCombo.Focus();
            return;
        }

        LunarDate lunar = LunarCalendarEngine.GetLunarDate(_selectedDate);
        var item = new ReminderItem
        {
            Title = title,
            CalendarType = _circleRemCalType,
            Recurrence = _circleRemRecurrence,
            Year = _circleRemCalType == ReminderCalendarType.Solar ? _selectedDate.Year : lunar.Year,
            Month = _circleRemCalType == ReminderCalendarType.Solar ? _selectedDate.Month : lunar.Month,
            Day = _circleRemCalType == ReminderCalendarType.Solar ? _selectedDate.Day : lunar.Day,
            IsLeapMonth = _circleRemCalType == ReminderCalendarType.Lunar && lunar.IsLeapMonth,
            RemindTime = timeText
        };

        DateTime now = DateTime.Now;
        var todayLunar = GetCachedTodayLunar();
        string? suppressedNotified = ReminderService.ShouldSuppressImmediateAlertOnCreate(item, now, todayLunar)
            ? now.ToString("yyyy-MM-dd")
            : null;
        item.LastNotifiedDate = suppressedNotified;

        bool wasEditing = !string.IsNullOrEmpty(_circleEditingReminderId);
        if (wasEditing)
        {
            _reminderService.Update(
                _circleEditingReminderId!,
                title,
                _circleRemCalType,
                _circleRemRecurrence,
                item.Year,
                item.Month,
                item.Day,
                item.IsLeapMonth,
                timeText,
                suppressedNotified);
        }
        else
        {
            _reminderService.Add(item);
        }

        _circleEditingReminderId = null;
        CircleRemSaveBtn.Content = "Lưu";
        CircleRemTitleBox.Clear();
        ResetCircleReminderTimeToDefault();
        BuildCalendarMonth();
        UpdateSelectedDayDetails(_selectedDate);

        if (!wasEditing && _settings.AutoOpenGoogleCalendarOnAdd)
        {
            CloudSyncHelper.OpenInGoogleCalendar(item);
        }
    }

    // --- Cultural Shapes (Tear-Off Bloc, Vertical Scroll, Moon Phase) Sync & Quick Reminder Handlers ---

    private void UpdateCulturalShapesDayData(DateTime solarDate, LunarDate lunar, string weekday, string qualityTag, bool isOtherDay)
    {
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

        // 1. Tear-Off Bloc (Lịch Xé Bloc Truyền Thống)
        BlocYearSpineText.Text = $"{lunar.YearCanChi.ToUpperInvariant()} · {solarDate.Year}";
        BlocSolarMonthYearText.Text = $"THÁNG {solarDate.Month} · {solarDate.Year}";
        BlocWeekdayText.Text = weekday.ToUpperInvariant();
        BlocWeekdayText.Foreground = isHolidayOrSun ? sundayBrush : primaryBrush;
        BlocSolarDayText.Text = solarDate.Day.ToString();
        BlocSolarDayText.Foreground = isHolidayOrSun ? sundayBrush : GetWidgetBrush("BigSolarNumBrush");
        BlocHolidayText.Text = lunar.HolidayName ?? string.Empty;
        BlocHolidayText.Visibility = !string.IsNullOrEmpty(lunar.HolidayName) ? Visibility.Visible : Visibility.Collapsed;
        BlocLunarDayText.Text = lunar.Day.ToString();
        BlocLunarMonthText.Text = $"Thg {lunar.MonthName} {lunar.YearCanChi}";
        BlocLunarCanChiText.Text = $"Ngày {lunar.DayCanChi} · Tháng {lunar.MonthCanChi}";
        BlocSolarTermQualityText.Text = metaLine;
        BlocSolarTermQualityText.Foreground = qualityBrush;
        BlocAuspiciousText.Text = $"Giờ tốt: {lunar.AuspiciousHours}";
        BlocTodayBtn.Visibility = isOtherDay ? Visibility.Visible : Visibility.Collapsed;
        UpdateBlocProverbText(solarDate, lunar);
        BuildBlocWeekStrip(solarDate);

        // 2. Vertical Scroll (Cuốn Thư Dọc)
        ScrollWeekdayText.Text = weekday.ToUpperInvariant();
        ScrollWeekdayText.Foreground = isHolidayOrSun ? sundayBrush : GetWidgetBrush("AccentGoldBrush");
        ScrollSolarDayText.Text = solarDate.Day.ToString();
        ScrollSolarDayText.Foreground = isHolidayOrSun ? sundayBrush : GetWidgetBrush("BigSolarNumBrush");
        ScrollSolarMonthText.Text = $"Thg {solarDate.Month} · {solarDate.Year}";
        ScrollHolidayText.Text = lunar.HolidayName ?? string.Empty;
        ScrollHolidayText.Visibility = !string.IsNullOrEmpty(lunar.HolidayName) ? Visibility.Visible : Visibility.Collapsed;
        ScrollLunarDayText.Text = lunar.Day.ToString();
        ScrollLunarMonthText.Text = $"Thg {lunar.MonthName} {lunar.YearCanChi}";
        ScrollLunarCanChiText.Text = $"Ngày {lunar.DayCanChi}";
        ScrollMetaPillText.Text = metaLine;
        ScrollMetaPillText.Foreground = qualityBrush;
        ScrollTodayBtn.Visibility = isOtherDay ? Visibility.Visible : Visibility.Collapsed;

        // 3. Moon Phase (Tuần Trăng Âm Lịch)
        MoonPhaseInfo moon = LunarPhaseService.GetPhaseInfo(solarDate, lunar);
        string litPathData = LunarPhaseService.BuildLitMoonPathData(69.0, 69.0, 52.0, moon.PhaseProgress);
        if (string.IsNullOrEmpty(litPathData))
        {
            MoonLitPath.Data = null;
            MoonLitPath.Visibility = Visibility.Collapsed;
        }
        else
        {
            var geo = Geometry.Parse(litPathData);
            geo.Freeze();
            MoonLitPath.Data = geo;
            MoonLitPath.Visibility = Visibility.Visible;
        }
        MoonGlowHalo.Opacity = Math.Clamp(0.12 + (moon.IlluminationPercent / 100.0) * 0.72, 0.12, 0.86);
        MoonPhaseTitleText.Text = $"{moon.PhaseNameVi} · {moon.IlluminationPercent:0}% sáng";
        MoonPhaseNoteText.Text = moon.PoeticNote;
        MoonMetaPillText.Text = metaLine;
        MoonMetaPillText.Foreground = qualityBrush;
        MoonFullCountdownText.Text = moon.DaysToFullMoon == 0
            ? "Hôm nay là Rằm!"
            : $"Rằm: Còn {moon.DaysToFullMoon} ngày";
        MoonNewCountdownText.Text = moon.DaysToNewMoon == 0
            ? "Hôm nay Mùng 1!"
            : $"Mùng 1: Còn {moon.DaysToNewMoon} ngày";
        MoonSolarDayText.Text = solarDate.Day.ToString();
        MoonSolarDayText.Foreground = isHolidayOrSun ? sundayBrush : GetWidgetBrush("BigSolarNumBrush");
        MoonSolarSubText.Text = $"Thg {solarDate.Month} · {solarDate.Year}";
        MoonWeekdayText.Text = !string.IsNullOrEmpty(lunar.HolidayName) ? lunar.HolidayName : weekday;
        MoonWeekdayText.Foreground = isHolidayOrSun ? sundayBrush : secondaryBrush;
        MoonLunarDayText.Text = lunar.Day.ToString();
        MoonLunarMonthText.Text = $"Thg {lunar.MonthName} {lunar.YearCanChi}";
        MoonLunarCanChiText.Text = $"Ngày {lunar.DayCanChi}";
        MoonTodayBtn.Visibility = isOtherDay ? Visibility.Visible : Visibility.Collapsed;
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

            var stack = new StackPanel { HorizontalAlignment = System.Windows.HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            stack.Children.Add(new TextBlock
            {
                Text = dayLabels[i],
                FontSize = 7.8,
                FontWeight = FontWeights.Bold,
                Foreground = i == 6 ? sundayBrush : mutedBrush,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center
            });
            stack.Children.Add(new TextBlock
            {
                Text = dt.Day.ToString(),
                FontSize = 11.8,
                FontWeight = isSelected || isToday ? FontWeights.Bold : FontWeights.SemiBold,
                Foreground = isSunOrHol ? sundayBrush : primaryBrush,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                Margin = new Thickness(0, 0.5, 0, 0)
            });

            var lunarRow = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Center };
            lunarRow.Children.Add(new TextBlock
            {
                Text = ld.Day == 1 ? $"1/{ld.Month}" : ld.Day.ToString(),
                FontSize = 7.8,
                FontWeight = ld.Day is 1 or 15 ? FontWeights.Bold : FontWeights.Normal,
                Foreground = ld.Day is 1 or 15 ? sundayBrush : mutedBrush
            });
            if (hasReminder)
            {
                lunarRow.Children.Add(new System.Windows.Shapes.Ellipse
                {
                    Width = 3.5,
                    Height = 3.5,
                    Fill = reminderBrush,
                    Margin = new Thickness(2, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            stack.Children.Add(lunarRow);

            var cellBorder = new Border
            {
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(1, 3, 1, 3),
                Margin = new Thickness(1, 0, 1, 0),
                Background = isToday ? todayBg : (isSelected ? selectedBg : System.Windows.Media.Brushes.Transparent),
                BorderBrush = isSelected || isToday ? accentGold : System.Windows.Media.Brushes.Transparent,
                BorderThickness = new Thickness(isSelected || isToday ? 1.1 : 0),
                Child = stack
            };

            DateTime capturedDate = dt;
            var btn = new WpfButton
            {
                Content = cellBorder,
                Background = System.Windows.Media.Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                Cursor = WpfCursors.Hand,
                FocusVisualStyle = null,
                ToolTip = $"{LunarCalendarEngine.GetVietnameseDayOfWeek(dt.DayOfWeek)}, {dt:dd/MM/yyyy} · ÂL {ld.Day}/{ld.MonthName}"
            };
            btn.Click += (_, _) =>
            {
                int delta = (capturedDate.Date - _selectedDate.Date).Days;
                if (delta == 0) return;
                _selectedDate = capturedDate.Date;
                _blocProverbExtraOffset = 0;
                if (capturedDate.Month != _displayedMonth.Month || capturedDate.Year != _displayedMonth.Year)
                {
                    _displayedMonth = new DateTime(capturedDate.Year, capturedDate.Month, 1);
                    BuildCalendarMonth();
                }
                UpdateSelectedDayDetails(_selectedDate);
                PlayBlocTearAnimation(delta);
            };
            BlocWeekDaysGrid.Children.Add(btn);
        }
    }

    private void BlocProverbCard_Click(object sender, MouseButtonEventArgs e)
    {
        _blocProverbExtraOffset = (_blocProverbExtraOffset + 1) % Math.Max(1, VietnameseProverbService.Count);
        UpdateBlocProverbText(_selectedDate, LunarCalendarEngine.GetLunarDate(_selectedDate));
        e.Handled = true;
    }

    private void RestoreSubCardBordersAfterFestival()
    {
        bool isBorderless = _settings.FrameStyle == WidgetFrameStyle.Borderless;
        bool useFrameSubtle = _settings.FrameStyle is WidgetFrameStyle.GoldGlow
            or WidgetFrameStyle.ClassicLongevity
            or WidgetFrameStyle.ClassicImperial
            or WidgetFrameStyle.ClassicCoin
            or WidgetFrameStyle.ClassicLacquered;

        var borderBrush = isBorderless
            ? System.Windows.Media.Brushes.Transparent
            : GetWidgetBrush(useFrameSubtle ? "FrameSubtleBrush" : "SubCardBorderBrush");
        var thickness = new Thickness(isBorderless ? 0 : 1);

        HeroSectionCard.BorderBrush = borderBrush;
        HeroSectionCard.BorderThickness = thickness;
        ClockWeatherCard.BorderBrush = borderBrush;
        ClockWeatherCard.BorderThickness = thickness;
        VanNienInfoStrip.BorderBrush = borderBrush;
        VanNienInfoStrip.BorderThickness = thickness;
    }

    private void PlayBlocTearAnimation(int deltaDays)
    {
        double dir = deltaDays >= 0 ? 1.0 : -1.0;
        var duration = TimeSpan.FromMilliseconds(190);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        var slideY = new DoubleAnimation(-6 * dir, 0, duration) { EasingFunction = ease };
        var tilt = new DoubleAnimation(-1.2 * dir, 0, duration) { EasingFunction = ease };
        var fade = new DoubleAnimation(0.82, 1.0, duration) { EasingFunction = ease };
        Timeline.SetDesiredFrameRate(slideY, 30);
        Timeline.SetDesiredFrameRate(tilt, 30);
        Timeline.SetDesiredFrameRate(fade, 30);

        BlocTearTranslate.BeginAnimation(TranslateTransform.YProperty, slideY);
        BlocTearRotate.BeginAnimation(RotateTransform.AngleProperty, tilt);
        BlocPaperSheet.BeginAnimation(OpacityProperty, fade);
    }

    private void CulturalToggleReminders_Click(object sender, RoutedEventArgs e)
    {
        bool opening = CulturalReminderDrawer.Visibility != Visibility.Visible;
        CulturalReminderDrawer.Visibility = opening ? Visibility.Visible : Visibility.Collapsed;
        CulturalRemErrorText.Visibility = Visibility.Collapsed;
        if (opening)
        {
            _culturalEditingReminderId = null;
            CulturalRemSaveBtn.Content = "Lưu";
            ResetCulturalReminderTimeToDefault();
            CulturalRemTitleBox.Focus();
        }
    }

    private void CulturalCloseReminders_Click(object sender, RoutedEventArgs e)
    {
        _culturalEditingReminderId = null;
        CulturalRemSaveBtn.Content = "Lưu";
        CulturalReminderDrawer.Visibility = Visibility.Collapsed;
        CulturalRemErrorText.Visibility = Visibility.Collapsed;
    }

    private void CulturalEditReminder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not WpfButton { Tag: ReminderItem item }) return;
        _culturalEditingReminderId = item.Id;
        _culturalRemCalType = item.CalendarType;
        _culturalRemRecurrence = item.Recurrence;
        CulturalRemCalBtn.Content = _culturalRemCalType == ReminderCalendarType.Solar ? "Dương" : "Âm";
        CulturalRemRecBtn.Content = _culturalRemRecurrence switch
        {
            ReminderRecurrence.Monthly => "Tháng",
            ReminderRecurrence.Yearly => "Năm",
            _ => "1 lần"
        };
        CulturalRemTitleBox.Text = item.Title;
        if (!string.IsNullOrWhiteSpace(item.RemindTime) && ReminderService.TryParseTime(item.RemindTime, out TimeSpan parsedEdit))
        {
            CulturalRemHourCombo.Text = $"{parsedEdit.Hours:00}";
            CulturalRemMinuteCombo.Text = $"{parsedEdit.Minutes:00}";
        }
        else
        {
            CulturalRemHourCombo.Text = AllDayHourLabel;
            CulturalRemMinuteCombo.Text = "00";
        }
        CulturalRemSaveBtn.Content = "Sửa";
        CulturalRemErrorText.Visibility = Visibility.Collapsed;
        CulturalRemTitleBox.Focus();
        CulturalRemTitleBox.CaretIndex = CulturalRemTitleBox.Text.Length;
    }

    private void CulturalRemTitleBox_TextChanged(object sender, TextChangedEventArgs e) =>
        CulturalRemPlaceholder.Visibility = string.IsNullOrEmpty(CulturalRemTitleBox.Text) ? Visibility.Visible : Visibility.Collapsed;

    private void CulturalRemCalToggle_Click(object sender, RoutedEventArgs e)
    {
        _culturalRemCalType = _culturalRemCalType == ReminderCalendarType.Solar
            ? ReminderCalendarType.Lunar
            : ReminderCalendarType.Solar;
        CulturalRemCalBtn.Content = _culturalRemCalType == ReminderCalendarType.Solar ? "Dương" : "Âm";
    }

    private void CulturalRemRecToggle_Click(object sender, RoutedEventArgs e)
    {
        _culturalRemRecurrence = _culturalRemRecurrence switch
        {
            ReminderRecurrence.None => ReminderRecurrence.Monthly,
            ReminderRecurrence.Monthly => ReminderRecurrence.Yearly,
            _ => ReminderRecurrence.None
        };
        CulturalRemRecBtn.Content = _culturalRemRecurrence switch
        {
            ReminderRecurrence.Monthly => "Tháng",
            ReminderRecurrence.Yearly => "Năm",
            _ => "1 lần"
        };
    }

    private void CulturalRemTitleBox_KeyDown(object sender, WpfKeyEventArgs e)
    {
        if (e.Key == WpfKey.Enter)
        {
            CulturalSaveReminder_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == WpfKey.Escape)
        {
            CulturalCloseReminders_Click(sender, e);
            e.Handled = true;
        }
    }

    private void CulturalSaveReminder_Click(object sender, RoutedEventArgs e)
    {
        CulturalRemErrorText.Visibility = Visibility.Collapsed;
        string title = CulturalRemTitleBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            CulturalRemErrorText.Text = "Vui lòng nhập nội dung nhắc việc.";
            CulturalRemErrorText.Visibility = Visibility.Visible;
            CulturalRemTitleBox.Focus();
            return;
        }

        if (!TryReadHourMinuteCombos(CulturalRemHourCombo, CulturalRemMinuteCombo, out string? timeText))
        {
            CulturalRemErrorText.Text = "Giờ (00–23) hoặc Phút (00–59) chưa hợp lệ.";
            CulturalRemErrorText.Visibility = Visibility.Visible;
            CulturalRemHourCombo.Focus();
            return;
        }

        LunarDate lunar = LunarCalendarEngine.GetLunarDate(_selectedDate);
        var item = new ReminderItem
        {
            Title = title,
            CalendarType = _culturalRemCalType,
            Recurrence = _culturalRemRecurrence,
            Year = _culturalRemCalType == ReminderCalendarType.Solar ? _selectedDate.Year : lunar.Year,
            Month = _culturalRemCalType == ReminderCalendarType.Solar ? _selectedDate.Month : lunar.Month,
            Day = _culturalRemCalType == ReminderCalendarType.Solar ? _selectedDate.Day : lunar.Day,
            IsLeapMonth = _culturalRemCalType == ReminderCalendarType.Lunar && lunar.IsLeapMonth,
            RemindTime = timeText
        };

        DateTime now = DateTime.Now;
        var todayLunar = GetCachedTodayLunar();
        string? suppressedNotified = ReminderService.ShouldSuppressImmediateAlertOnCreate(item, now, todayLunar)
            ? now.ToString("yyyy-MM-dd")
            : null;
        item.LastNotifiedDate = suppressedNotified;

        bool wasEditing = !string.IsNullOrEmpty(_culturalEditingReminderId);
        if (wasEditing)
        {
            _reminderService.Update(
                _culturalEditingReminderId!,
                title,
                _culturalRemCalType,
                _culturalRemRecurrence,
                item.Year,
                item.Month,
                item.Day,
                item.IsLeapMonth,
                timeText,
                suppressedNotified);
        }
        else
        {
            _reminderService.Add(item);
        }

        _culturalEditingReminderId = null;
        CulturalRemSaveBtn.Content = "Lưu";
        CulturalRemTitleBox.Clear();
        ResetCulturalReminderTimeToDefault();
        BuildCalendarMonth();
        UpdateSelectedDayDetails(_selectedDate);

        if (!wasEditing && _settings.AutoOpenGoogleCalendarOnAdd)
        {
            CloudSyncHelper.OpenInGoogleCalendar(item);
        }
    }

    private void ExitApplication()
    {
        _isExiting = true;
        Close();
        WpfApplication.Current.Shutdown();
    }
}
