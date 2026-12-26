using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using AmLichDesktop.Models;
using AmLichUbuntu.Services;

namespace AmLichUbuntu;

public partial class SettingsWindow : Window
{
    private readonly MainWindow _host;
    private readonly AppSettings _originalSnapshot;
    private readonly int _originalBgIndex;
    private bool _isSyncing = true;
    private bool _isCommitted;
    private int _lastThumbIdx = -1;

    private WidgetShapeStyle _draftShape;
    private WidgetDisplayMode _draftDisplayMode;
    private WidgetTheme _draftTheme;
    private WidgetLayerMode _draftLayerMode;
    private double _draftOpacity;
    private double _draftTextOpacity;
    private WidgetFrameStyle _draftFrameStyle;
    private WidgetFontStyle _draftFontStyle;
    private WidgetSizeScale _draftSizeScale;
    private bool _draftStartup;
    private WidgetBackgroundMode _draftBgMode;
    private int _draftFixedBgIndex;
    private double _draftBgOpacity;
    private ReminderAlertPosition _draftAlertPosition;
    private ReminderViewFilter _draftRemFilter;
    private string _draftCustomFolder = string.Empty;
    private bool _draftAutoGCal;
    private bool _draftDndMode;
    private bool _draftDesktopEffects;
    private bool _draftCelebrationSound;
    private double _draftCelebrationVolume;
    private bool _draftShowDailyProverb;
    private int _activeTabIndex;

    public SettingsWindow()
    {
        _host = null!;
        _originalSnapshot = new AppSettings();
        InitializeComponent();
    }

    public SettingsWindow(MainWindow host)
    {
        _host = host;
        _originalSnapshot = Clone(host.CurrentSettings);
        _originalBgIndex = host.ActiveBackgroundIndex;

        InitializeComponent();

        foreach (var bg in UbuntuBackgroundService.AllBackgrounds)
            BgPickerCombo.Items.Add(bg.Title);

        SyncFromSettings(_host.CurrentSettings);
        UbuntuImeHelper.Attach(WeatherCityBox);
        Opened += (_, _) => PositionBesideHost();
        Closing += (_, _) =>
        {
            BgThumbnailImage.Source = null;
            if (!_isCommitted) _host.RestoreSettingsSnapshot(_originalSnapshot, _originalBgIndex);
        };
    }

    private static AppSettings Clone(AppSettings s) => new()
    {
        ShapeStyle = s.ShapeStyle,
        DisplayMode = s.DisplayMode,
        IsBlocMonthExpanded = s.IsBlocMonthExpanded,
        Theme = s.Theme,
        LayerMode = s.LayerMode,
        Opacity = s.Opacity,
        TextOpacity = s.TextOpacity,
        FrameStyle = s.FrameStyle,
        FontStyle = s.FontStyle,
        SizeScale = s.SizeScale,
        StartWithWindows = s.StartWithWindows,
        WeatherCity = s.WeatherCity,
        WeatherLatitude = s.WeatherLatitude,
        WeatherLongitude = s.WeatherLongitude,
        WeatherResolvedLocation = s.WeatherResolvedLocation,
        BackgroundMode = s.BackgroundMode,
        FixedBackgroundIndex = s.FixedBackgroundIndex,
        BackgroundOpacity = s.BackgroundOpacity,
        ReminderAlertPosition = s.ReminderAlertPosition,
        ReminderViewFilter = s.ReminderViewFilter,
        CustomRemindersFolder = s.CustomRemindersFolder,
        AutoOpenGoogleCalendarOnAdd = s.AutoOpenGoogleCalendarOnAdd,
        DoNotDisturbMode = s.DoNotDisturbMode,
        EnableDesktopCelebrationEffects = s.EnableDesktopCelebrationEffects,
        EnableCelebrationSound = s.EnableCelebrationSound,
        CelebrationVolume = s.CelebrationVolume,
        ShowDailyProverb = s.ShowDailyProverb
    };

    private void PositionBesideHost()
    {
        var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
        double scale = screen?.Scaling > 0 ? screen.Scaling : 1.0;
        int myW = (int)(700 * scale);
        int hostW = (int)(Math.Max(380, _host.Bounds.Width) * scale);
        int targetX = _host.Position.X - myW - (int)(8 * scale);
        if (screen is not null && targetX < screen.WorkingArea.X)
            targetX = Math.Max(screen.WorkingArea.X + 8, _host.Position.X + hostW + (int)(8 * scale));
        Position = new PixelPoint(Math.Max(0, targetX), Math.Max(0, _host.Position.Y));
    }

    public void SyncFromSettings(AppSettings s)
    {
        _isSyncing = true;
        _draftShape = s.ShapeStyle;
        _draftDisplayMode = s.DisplayMode;
        _draftTheme = s.Theme;
        _draftLayerMode = s.LayerMode;
        _draftOpacity = Math.Clamp(s.Opacity, 0.0, 1.0);
        _draftTextOpacity = Math.Clamp(s.TextOpacity, 0.25, 1.0);
        _draftFrameStyle = s.FrameStyle;
        _draftFontStyle = s.FontStyle;
        _draftSizeScale = s.SizeScale;
        _draftStartup = s.StartWithWindows;
        _draftBgMode = s.BackgroundMode;
        _draftFixedBgIndex = Math.Clamp(s.FixedBackgroundIndex, 1, UbuntuBackgroundService.TotalCount);
        _draftBgOpacity = Math.Clamp(s.BackgroundOpacity, 0.15, 0.80);
        _draftAlertPosition = s.ReminderAlertPosition;
        _draftRemFilter = s.ReminderViewFilter;
        _draftCustomFolder = s.CustomRemindersFolder ?? string.Empty;
        _draftAutoGCal = s.AutoOpenGoogleCalendarOnAdd;
        _draftDndMode = s.DoNotDisturbMode;
        _draftDesktopEffects = s.EnableDesktopCelebrationEffects;
        _draftCelebrationSound = s.EnableCelebrationSound;
        _draftCelebrationVolume = Math.Clamp(s.CelebrationVolume, 0.10, 1.0);
        _draftShowDailyProverb = s.ShowDailyProverb;

        OpacitySlider.Value = _draftOpacity;
        OpacityValueText.Text = $"{(int)Math.Round(_draftOpacity * 100)}%";
        TextOpacitySlider.Value = _draftTextOpacity;
        TextOpacityValueText.Text = $"{(int)Math.Round(_draftTextOpacity * 100)}%";
        BgOpacitySlider.Value = _draftBgOpacity;
        BgOpacityValueText.Text = $"{(int)Math.Round(_draftBgOpacity * 100)}%";
        BgPickerCombo.SelectedIndex = _draftFixedBgIndex - 1;
        WeatherCityBox.Text = s.WeatherCity ?? string.Empty;
        UpdateResolvedLocationStatus(s.WeatherResolvedLocation);
        StartupCheck.IsChecked = _draftStartup;
        AutoUpdateCheck.IsChecked = s.AutoCheckUpdates;
        AuthorVersionText.Text = $"{AmLichDesktop.Services.UpdateService.GetCurrentVersionDisplay()} · Tác giả: hophuonglam@outlook.com";
        AutoGoogleCalCheck.IsChecked = _draftAutoGCal;
        DndModeCheck.IsChecked = _draftDndMode;
        DesktopEffectsCheck.IsChecked = _draftDesktopEffects;
        CelebrationSoundCheck.IsChecked = _draftCelebrationSound;
        ShowDailyProverbCheck.IsChecked = _draftShowDailyProverb;
        CelebrationVolumeSlider.Value = _draftCelebrationVolume;
        CelebrationVolumeValueText.Text = $"{(int)Math.Round(_draftCelebrationVolume * 100)}%";
        CelebrationAudioSection.IsVisible = _draftDesktopEffects;

        ApplyActiveTabVisuals();
        RefreshVisuals();
        _isSyncing = false;
    }

    private void ApplyActiveTabVisuals()
    {
        TabLayoutPanel.IsVisible = _activeTabIndex == 0;
        TabThemePanel.IsVisible = _activeTabIndex == 1;
        TabReminderPanel.IsVisible = _activeTabIndex == 2;
        TabSystemPanel.IsVisible = _activeTabIndex == 3;

        SetBtn(TabLayoutBtn, _activeTabIndex == 0);
        SetBtn(TabThemeBtn, _activeTabIndex == 1);
        SetBtn(TabReminderBtn, _activeTabIndex == 2);
        SetBtn(TabSystemBtn, _activeTabIndex == 3);
    }

    private void TabLayout_Click(object? s, RoutedEventArgs e) { _activeTabIndex = 0; ApplyActiveTabVisuals(); }
    private void TabTheme_Click(object? s, RoutedEventArgs e) { _activeTabIndex = 1; ApplyActiveTabVisuals(); }
    private void TabReminder_Click(object? s, RoutedEventArgs e) { _activeTabIndex = 2; ApplyActiveTabVisuals(); }
    private void TabSystem_Click(object? s, RoutedEventArgs e) { _activeTabIndex = 3; ApplyActiveTabVisuals(); }

    public void UpdateResolvedLocationStatus(string? loc)
    {
        WeatherCurrentStatusText.Text = !string.IsNullOrWhiteSpace(loc)
            ? $"Vị trí đang dùng: {loc}"
            : "Vị trí đang dùng: Tự động định vị";
    }

    private IBrush GetAppBrush(string key) =>
        Application.Current is not null && Application.Current.Resources.TryGetValue(key, out object? v) && v is IBrush b ? b : Brushes.Gray;

    private void SetBtn(Button btn, bool active)
    {
        btn.Background = GetAppBrush(active ? "AccentSoftBrush" : "HeaderBgBrush");
        btn.BorderBrush = GetAppBrush(active ? "AccentGoldBrush" : "WidgetBorderBrush");
        btn.BorderThickness = new Thickness(active ? 1.5 : 1.0);
    }

    private void RefreshVisuals()
    {
        bool isCircular = _draftShape == WidgetShapeStyle.CircularMedallion;
        bool isCompactCustom = isCircular || _draftShape is WidgetShapeStyle.TearOffBloc or WidgetShapeStyle.VerticalScroll or WidgetShapeStyle.MoonPhase;

        // Shape-aware option guards
        if (isCompactCustom)
        {
            if (_draftDisplayMode is WidgetDisplayMode.FullCalendar or WidgetDisplayMode.AuspiciousInfo)
                _draftDisplayMode = WidgetDisplayMode.ClockRemindersAndWeather;
        }
        if (isCircular && _draftFrameStyle == WidgetFrameStyle.SharpMinimal)
            _draftFrameStyle = WidgetFrameStyle.ClassicDouble;

        SetBtn(ShapeVerticalBtn, _draftShape is WidgetShapeStyle.Rectangle or WidgetShapeStyle.ArchDome);
        SetBtn(ShapeOctagonBtn, _draftShape == WidgetShapeStyle.OctagonChamfer);
        SetBtn(ShapeHorizontalBtn, _draftShape == WidgetShapeStyle.HorizontalWide);
        SetBtn(ShapeCircularBtn, _draftShape == WidgetShapeStyle.CircularMedallion);
        SetBtn(ShapeBlocBtn, _draftShape == WidgetShapeStyle.TearOffBloc);
        SetBtn(ShapeScrollBtn, _draftShape == WidgetShapeStyle.VerticalScroll);
        SetBtn(ShapeMoonBtn, _draftShape == WidgetShapeStyle.MoonPhase);

        ModeAuspiciousBtn.IsVisible = !isCompactCustom;
        ModeFullBtn.IsVisible = !isCompactCustom;
        DisplayModeGrid.Columns = isCompactCustom ? 2 : 4;
        FrameSharpBtn.IsEnabled = !isCircular;
        FrameSharpBtn.Opacity = isCircular ? 0.38 : 1.0;

        SetBtn(ModeClockBtn, _draftDisplayMode == WidgetDisplayMode.ClockAndReminders);
        SetBtn(ModeAuspiciousBtn, _draftDisplayMode == WidgetDisplayMode.AuspiciousInfo);
        SetBtn(ModeWeatherBtn, _draftDisplayMode == WidgetDisplayMode.ClockRemindersAndWeather);
        SetBtn(ModeFullBtn, _draftDisplayMode == WidgetDisplayMode.FullCalendar);

        ModeHintText.Text = _draftShape switch
        {
            WidgetShapeStyle.TearOffBloc => "Lịch Xé Bloc: Gáy đồng bộ màu khung, lịch tuần T2–CN & Nhắc việc.",
            WidgetShapeStyle.VerticalScroll => "Cuốn Thư Dọc: Trục tranh thư pháp mảnh gọn sát mép màn hình.",
            WidgetShapeStyle.MoonPhase => "Tuần Trăng: Pha Mặt Trăng thiên văn theo ngày Âm & đếm ngược Rằm.",
            _ => _draftDisplayMode switch
            {
                WidgetDisplayMode.ClockAndReminders => "Gọn: Dương/Âm lịch, Đồng hồ & Nhắc việc.",
                WidgetDisplayMode.AuspiciousInfo => "Hoàng đạo: Mệnh ngày, Giờ hoàng đạo, Tuổi xung & Nhắc việc.",
                WidgetDisplayMode.ClockRemindersAndWeather => "Thời tiết: Đồng hồ, Thời tiết + Dự báo 5 ngày & Nhắc việc.",
                _ => "Đầy đủ: Thời tiết, Hoàng đạo, Lịch tháng & Nhắc việc."
            }
        };

        bool usesWeather = _draftDisplayMode is WidgetDisplayMode.ClockRemindersAndWeather or WidgetDisplayMode.FullCalendar;
        WeatherLocationCard.IsVisible = usesWeather;

        // Show Daily Proverb toggle ONLY on shapes that support it; completely hide on Hình Tròn & Cuốn Thư!
        bool supportsProverbToggle = _draftShape is WidgetShapeStyle.Rectangle
            or WidgetShapeStyle.ArchDome
            or WidgetShapeStyle.OctagonChamfer
            or WidgetShapeStyle.HorizontalWide
            or WidgetShapeStyle.TearOffBloc
            or WidgetShapeStyle.MoonPhase;
        ShowDailyProverbCheck.IsVisible = supportsProverbToggle;
        if (supportsProverbToggle)
        {
            ShowDailyProverbCheck.Content = _draftShape switch
            {
                WidgetShapeStyle.HorizontalWide => "Hiện Ca dao – Tục ngữ (phía trên Nhắc việc)",
                WidgetShapeStyle.TearOffBloc => "Hiện Ca dao – Tục ngữ trên tờ lịch Bloc",
                WidgetShapeStyle.MoonPhase => "Hiện Ca dao – Tục ngữ (phía trên Thời tiết)",
                _ => "Hiện Ca dao – Tục ngữ (phía trên Thời tiết)"
            };
        }

        SetBtn(BgNoneBtn, _draftBgMode == WidgetBackgroundMode.None);
        SetBtn(BgRandomBtn, _draftBgMode == WidgetBackgroundMode.Random);
        SetBtn(BgFixedBtn, _draftBgMode == WidgetBackgroundMode.Fixed);

        bool hasBg = _draftBgMode != WidgetBackgroundMode.None;
        BgActiveControlsGrid.IsVisible = hasBg;
        BgRandomRow.IsVisible = _draftBgMode == WidgetBackgroundMode.Random;
        BgFixedRow.IsVisible = _draftBgMode == WidgetBackgroundMode.Fixed;

        int previewIdx = _draftBgMode == WidgetBackgroundMode.Fixed ? _draftFixedBgIndex : _host.ActiveBackgroundIndex;
        var activeBg = UbuntuBackgroundService.GetByIndex(previewIdx);
        BgRandomCurrentText.Text = activeBg.Title;
        if (hasBg && _lastThumbIdx != activeBg.Index)
        {
            BgThumbnailImage.Source = UbuntuBackgroundService.LoadBitmap(activeBg.Index, decodeWidth: 120);
            _lastThumbIdx = activeBg.Index;
        }

        // All 7 themes
        SetBtn(ThemeGreenBtn, _draftTheme == WidgetTheme.VanNienGreen);
        SetBtn(ThemeLightBtn, _draftTheme == WidgetTheme.LightPaper);
        SetBtn(ThemeSkyBtn, _draftTheme == WidgetTheme.MistySky);
        SetBtn(ThemeDarkBtn, _draftTheme == WidgetTheme.DarkGlass);
        SetBtn(ThemeRedBtn, _draftTheme == WidgetTheme.TraditionalRed);
        SetBtn(ThemeJadeBtn, _draftTheme == WidgetTheme.JadeNight);
        SetBtn(ThemeLacquerBtn, _draftTheme == WidgetTheme.LacquerGold);

        // All 15 frames
        SetBtn(FrameModernBtn, _draftFrameStyle == WidgetFrameStyle.ModernGlass);
        SetBtn(FrameBorderlessBtn, _draftFrameStyle == WidgetFrameStyle.Borderless);
        SetBtn(FrameGoldBtn, _draftFrameStyle == WidgetFrameStyle.GoldGlow);
        SetBtn(FrameSharpBtn, _draftFrameStyle == WidgetFrameStyle.SharpMinimal);
        SetBtn(FrameClassicBtn, _draftFrameStyle == WidgetFrameStyle.ClassicDouble);
        SetBtn(FrameLongevityBtn, _draftFrameStyle == WidgetFrameStyle.ClassicLongevity);
        SetBtn(FrameLotusBtn, _draftFrameStyle == WidgetFrameStyle.ClassicLotus);
        SetBtn(FrameDongSonBtn, _draftFrameStyle == WidgetFrameStyle.ClassicDongSon);
        SetBtn(FrameBambooBtn, _draftFrameStyle == WidgetFrameStyle.ClassicBamboo);
        SetBtn(FrameImperialBtn, _draftFrameStyle == WidgetFrameStyle.ClassicImperial);
        SetBtn(FrameCloudBtn, _draftFrameStyle == WidgetFrameStyle.ClassicCloud);
        SetBtn(FrameCoinBtn, _draftFrameStyle == WidgetFrameStyle.ClassicCoin);
        SetBtn(FrameApricotBtn, _draftFrameStyle == WidgetFrameStyle.ClassicApricot);
        SetBtn(FrameScrollBtn, _draftFrameStyle == WidgetFrameStyle.ClassicScroll);
        SetBtn(FrameLacqueredBtn, _draftFrameStyle == WidgetFrameStyle.ClassicLacquered);

        // Font & Size Scale
        SetBtn(FontModernBtn, _draftFontStyle == WidgetFontStyle.Modern);
        SetBtn(FontSerifBtn, _draftFontStyle == WidgetFontStyle.ClassicSerif);
        SetBtn(FontSleekBtn, _draftFontStyle == WidgetFontStyle.SleekLight);
        SetBtn(ScaleSmallBtn, _draftSizeScale == WidgetSizeScale.Small);
        SetBtn(ScaleMediumBtn, _draftSizeScale == WidgetSizeScale.Medium);
        SetBtn(ScaleLargeBtn, _draftSizeScale == WidgetSizeScale.Large);

        // Reminders & Layer
        SetBtn(RemViewDayBtn, _draftRemFilter == ReminderViewFilter.ByDay);
        SetBtn(RemViewWeekBtn, _draftRemFilter == ReminderViewFilter.ByWeek);
        SetBtn(RemViewAllBtn, _draftRemFilter == ReminderViewFilter.All);
        SetBtn(AlertCenterBtn, _draftAlertPosition == ReminderAlertPosition.CenterScreen);
        SetBtn(AlertCornerBtn, _draftAlertPosition == ReminderAlertPosition.BottomRightCorner);
        SetBtn(LayerNormalBtn, _draftLayerMode != WidgetLayerMode.AlwaysOnTop);
        SetBtn(LayerTopBtn, _draftLayerMode == WidgetLayerMode.AlwaysOnTop);
        CelebrationAudioSection.IsVisible = _draftDesktopEffects;
        ApplyActiveTabVisuals();
    }

    private void PushPreview()
    {
        if (_draftShape is WidgetShapeStyle.CircularMedallion or WidgetShapeStyle.TearOffBloc or WidgetShapeStyle.VerticalScroll or WidgetShapeStyle.MoonPhase)
        {
            if (_draftDisplayMode is WidgetDisplayMode.FullCalendar or WidgetDisplayMode.AuspiciousInfo)
                _draftDisplayMode = WidgetDisplayMode.ClockRemindersAndWeather;
        }
        if (_draftShape == WidgetShapeStyle.CircularMedallion && _draftFrameStyle == WidgetFrameStyle.SharpMinimal)
            _draftFrameStyle = WidgetFrameStyle.ClassicDouble;

        _host.PreviewSettings(
            _draftShape, _draftDisplayMode, _draftTheme, _draftLayerMode, _draftOpacity, _draftTextOpacity,
            _draftFrameStyle, _draftFontStyle, _draftSizeScale, _draftBgMode, _draftFixedBgIndex, _draftBgOpacity,
            _draftAlertPosition, _draftRemFilter, _draftDndMode, _draftDesktopEffects, _draftCelebrationSound, _draftCelebrationVolume, _draftShowDailyProverb);
        RefreshVisuals();
    }

    private void TitleBar_PointerPressed(object? s, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }

    private void ShapeVertical_Click(object? s, RoutedEventArgs e) { _draftShape = WidgetShapeStyle.Rectangle; PushPreview(); }
    private void ShapeOctagon_Click(object? s, RoutedEventArgs e) { _draftShape = WidgetShapeStyle.OctagonChamfer; PushPreview(); }
    private void ShapeHorizontal_Click(object? s, RoutedEventArgs e) { _draftShape = WidgetShapeStyle.HorizontalWide; PushPreview(); }
    private void ShapeCircular_Click(object? s, RoutedEventArgs e) { _draftShape = WidgetShapeStyle.CircularMedallion; PushPreview(); }
    private void ShapeBloc_Click(object? s, RoutedEventArgs e) { _draftShape = WidgetShapeStyle.TearOffBloc; PushPreview(); }
    private void ShapeScroll_Click(object? s, RoutedEventArgs e) { _draftShape = WidgetShapeStyle.VerticalScroll; PushPreview(); }
    private void ShapeMoon_Click(object? s, RoutedEventArgs e) { _draftShape = WidgetShapeStyle.MoonPhase; PushPreview(); }
    private void ShowDailyProverbCheck_Changed(object? s, RoutedEventArgs e) { if (_isSyncing) return; _draftShowDailyProverb = ShowDailyProverbCheck.IsChecked == true; PushPreview(); }

    private void ModeClock_Click(object? s, RoutedEventArgs e) { _draftDisplayMode = WidgetDisplayMode.ClockAndReminders; PushPreview(); }
    private void ModeAuspicious_Click(object? s, RoutedEventArgs e) { _draftDisplayMode = WidgetDisplayMode.AuspiciousInfo; PushPreview(); }
    private void ModeWeather_Click(object? s, RoutedEventArgs e) { _draftDisplayMode = WidgetDisplayMode.ClockRemindersAndWeather; PushPreview(); }
    private void ModeFull_Click(object? s, RoutedEventArgs e) { _draftDisplayMode = WidgetDisplayMode.FullCalendar; PushPreview(); }

    private void BgNone_Click(object? s, RoutedEventArgs e) { _draftBgMode = WidgetBackgroundMode.None; PushPreview(); }
    private void BgRandom_Click(object? s, RoutedEventArgs e) { _draftBgMode = WidgetBackgroundMode.Random; PushPreview(); }
    private void BgFixed_Click(object? s, RoutedEventArgs e) { _draftBgMode = WidgetBackgroundMode.Fixed; PushPreview(); }
    private void ShuffleBg_Click(object? s, RoutedEventArgs e) { _draftBgMode = WidgetBackgroundMode.Random; _host.ShuffleBackgroundPreview(); RefreshVisuals(); }
    private void PrevBg_Click(object? s, RoutedEventArgs e) { _draftFixedBgIndex = _draftFixedBgIndex <= 1 ? UbuntuBackgroundService.TotalCount : _draftFixedBgIndex - 1; _isSyncing = true; BgPickerCombo.SelectedIndex = _draftFixedBgIndex - 1; _isSyncing = false; _draftBgMode = WidgetBackgroundMode.Fixed; PushPreview(); }
    private void NextBg_Click(object? s, RoutedEventArgs e) { _draftFixedBgIndex = _draftFixedBgIndex >= UbuntuBackgroundService.TotalCount ? 1 : _draftFixedBgIndex + 1; _isSyncing = true; BgPickerCombo.SelectedIndex = _draftFixedBgIndex - 1; _isSyncing = false; _draftBgMode = WidgetBackgroundMode.Fixed; PushPreview(); }
    private void BgPickerCombo_SelectionChanged(object? s, SelectionChangedEventArgs e) { if (_isSyncing || BgPickerCombo.SelectedIndex < 0) return; _draftFixedBgIndex = BgPickerCombo.SelectedIndex + 1; _draftBgMode = WidgetBackgroundMode.Fixed; PushPreview(); }

    private void BgOpacitySlider_ValueChanged(object? s, RangeBaseValueChangedEventArgs e) { if (_isSyncing || BgOpacityValueText is null) return; _draftBgOpacity = Math.Clamp(e.NewValue, 0.15, 0.80); BgOpacityValueText.Text = $"{(int)Math.Round(_draftBgOpacity * 100)}%"; PushPreview(); }
    private void OpacitySlider_ValueChanged(object? s, RangeBaseValueChangedEventArgs e) { if (_isSyncing || OpacityValueText is null) return; _draftOpacity = Math.Clamp(e.NewValue, 0.0, 1.0); OpacityValueText.Text = $"{(int)Math.Round(_draftOpacity * 100)}%"; PushPreview(); }
    private void TextOpacitySlider_ValueChanged(object? s, RangeBaseValueChangedEventArgs e) { if (_isSyncing || TextOpacityValueText is null) return; _draftTextOpacity = Math.Clamp(e.NewValue, 0.25, 1.0); TextOpacityValueText.Text = $"{(int)Math.Round(_draftTextOpacity * 100)}%"; PushPreview(); }

    private void ThemeGreen_Click(object? s, RoutedEventArgs e) { _draftTheme = WidgetTheme.VanNienGreen; PushPreview(); }
    private void ThemeLight_Click(object? s, RoutedEventArgs e) { _draftTheme = WidgetTheme.LightPaper; PushPreview(); }
    private void ThemeSky_Click(object? s, RoutedEventArgs e) { _draftTheme = WidgetTheme.MistySky; PushPreview(); }
    private void ThemeDark_Click(object? s, RoutedEventArgs e) { _draftTheme = WidgetTheme.DarkGlass; PushPreview(); }
    private void ThemeRed_Click(object? s, RoutedEventArgs e) { _draftTheme = WidgetTheme.TraditionalRed; PushPreview(); }
    private void ThemeJade_Click(object? s, RoutedEventArgs e) { _draftTheme = WidgetTheme.JadeNight; PushPreview(); }
    private void ThemeLacquer_Click(object? s, RoutedEventArgs e) { _draftTheme = WidgetTheme.LacquerGold; PushPreview(); }

    private void FrameModern_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ModernGlass; PushPreview(); }
    private void FrameBorderless_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.Borderless; PushPreview(); }
    private void FrameGold_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.GoldGlow; PushPreview(); }
    private void FrameSharp_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.SharpMinimal; PushPreview(); }
    private void FrameClassic_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicDouble; PushPreview(); }
    private void FrameLongevity_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicLongevity; PushPreview(); }
    private void FrameLotus_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicLotus; PushPreview(); }
    private void FrameDongSon_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicDongSon; PushPreview(); }
    private void FrameBamboo_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicBamboo; PushPreview(); }
    private void FrameImperial_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicImperial; PushPreview(); }
    private void FrameCloud_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicCloud; PushPreview(); }
    private void FrameCoin_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicCoin; PushPreview(); }
    private void FrameApricot_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicApricot; PushPreview(); }
    private void FrameScroll_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicScroll; PushPreview(); }
    private void FrameLacquered_Click(object? s, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicLacquered; PushPreview(); }

    private void FontModern_Click(object? s, RoutedEventArgs e) { _draftFontStyle = WidgetFontStyle.Modern; PushPreview(); }
    private void FontSerif_Click(object? s, RoutedEventArgs e) { _draftFontStyle = WidgetFontStyle.ClassicSerif; PushPreview(); }
    private void FontSleek_Click(object? s, RoutedEventArgs e) { _draftFontStyle = WidgetFontStyle.SleekLight; PushPreview(); }

    private void ScaleSmall_Click(object? s, RoutedEventArgs e) { _draftSizeScale = WidgetSizeScale.Small; PushPreview(); }
    private void ScaleMedium_Click(object? s, RoutedEventArgs e) { _draftSizeScale = WidgetSizeScale.Medium; PushPreview(); }
    private void ScaleLarge_Click(object? s, RoutedEventArgs e) { _draftSizeScale = WidgetSizeScale.Large; PushPreview(); }

    private void RemViewDay_Click(object? s, RoutedEventArgs e) { _draftRemFilter = ReminderViewFilter.ByDay; PushPreview(); }
    private void RemViewWeek_Click(object? s, RoutedEventArgs e) { _draftRemFilter = ReminderViewFilter.ByWeek; PushPreview(); }
    private void RemViewAll_Click(object? s, RoutedEventArgs e) { _draftRemFilter = ReminderViewFilter.All; PushPreview(); }
    private void AlertCenter_Click(object? s, RoutedEventArgs e) { _draftAlertPosition = ReminderAlertPosition.CenterScreen; PushPreview(); }
    private void AlertCorner_Click(object? s, RoutedEventArgs e) { _draftAlertPosition = ReminderAlertPosition.BottomRightCorner; PushPreview(); }
    private void TestReminderAlert_Click(object? s, RoutedEventArgs e) => _host.ShowPreviewReminderAlert(_draftAlertPosition);
    private void DndModeCheck_Changed(object? s, RoutedEventArgs e) { if (_isSyncing) return; _draftDndMode = DndModeCheck.IsChecked == true; PushPreview(); }
    private void DesktopEffectsCheck_Changed(object? s, RoutedEventArgs e) { if (_isSyncing) return; _draftDesktopEffects = DesktopEffectsCheck.IsChecked == true; PushPreview(); }
    private void CelebrationSoundCheck_Changed(object? s, RoutedEventArgs e) { if (_isSyncing) return; _draftCelebrationSound = CelebrationSoundCheck.IsChecked == true; PushPreview(); }
    private void CelebrationVolumeSlider_ValueChanged(object? s, RangeBaseValueChangedEventArgs e) { if (_isSyncing || CelebrationVolumeValueText is null) return; _draftCelebrationVolume = Math.Clamp(e.NewValue, 0.10, 1.0); CelebrationVolumeValueText.Text = $"{(int)Math.Round(_draftCelebrationVolume * 100)}%"; PushPreview(); }

    private void PreviewTetEffect_Click(object? s, RoutedEventArgs e) { PushPreview(); _host.TriggerDesktopCelebration(UbuntuCelebrationMode.TetFireworks, 18.0); }
    private void Preview30AprilEffect_Click(object? s, RoutedEventArgs e) { PushPreview(); _host.TriggerDesktopCelebration(UbuntuCelebrationMode.Reunification30AprilFireworks, 18.0); }
    private void PreviewMidAutumnEffect_Click(object? s, RoutedEventArgs e) { PushPreview(); _host.TriggerDesktopCelebration(UbuntuCelebrationMode.MidAutumnMoonLanterns, 20.0); }
    private void PreviewChristmasEffect_Click(object? s, RoutedEventArgs e) { PushPreview(); _host.TriggerDesktopCelebration(UbuntuCelebrationMode.ChristmasSnowfall, 20.0); }
    private void StopEffects_Click(object? s, RoutedEventArgs e) => _host.StopDesktopCelebration();

    private void LayerNormal_Click(object? s, RoutedEventArgs e) { _draftLayerMode = WidgetLayerMode.Normal; PushPreview(); }
    private void LayerTop_Click(object? s, RoutedEventArgs e) { _draftLayerMode = WidgetLayerMode.AlwaysOnTop; PushPreview(); }

    private void DetectCurrentLocation_Click(object? s, RoutedEventArgs e)
    {
        WeatherCityBox.Text = string.Empty;
        if (_draftDisplayMode is not (WidgetDisplayMode.ClockRemindersAndWeather or WidgetDisplayMode.FullCalendar))
            _draftDisplayMode = WidgetDisplayMode.ClockRemindersAndWeather;
        PushPreview();
        WeatherCurrentStatusText.Text = "Đang định vị vị trí hiện tại...";
        _host.PreviewDetectCurrentLocation();
    }

    private void CreateShortcut_Click(object? s, RoutedEventArgs e)
    {
        var (_, msg) = LinuxSettingsService.CreateUbuntuShortcuts();
        ShowSystemStatus(msg);
    }

    private void AutoUpdateCheck_Changed(object? s, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        _host.SetAutoCheckUpdates(AutoUpdateCheck.IsChecked == true);
    }

    private async void CheckUpdateNow_Click(object? s, RoutedEventArgs e)
    {
        CheckUpdateBtn.IsEnabled = false;
        CheckUpdateBtnText.Text = "Đang kiểm tra...";
        ShowSystemStatus("Đang kết nối GitHub Releases...");
        var (_, hasUpdate, msg) = await _host.CheckForUpdatesAsync(manualTrigger: true);
        CheckUpdateBtn.IsEnabled = true;
        CheckUpdateBtnText.Text = "Kiểm tra cập nhật";
        ShowSystemStatus(hasUpdate ? $"Đã mở bảng cập nhật ({msg})" : msg);
    }

    private async void ExportBackup_Click(object? s, RoutedEventArgs e)
    {
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Sao lưu cài đặt & nhắc việc Âm Lịch Việt Nam",
                SuggestedFileName = $"AmLich-Backup-{DateTime.Now:yyyyMMdd}.json",
                DefaultExtension = "json",
                FileTypeChoices = [new FilePickerFileType("JSON Backup") { Patterns = ["*.json"] }]
            });
            string? path = file?.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            LinuxSettingsService.ExportBackup(path, _host.CurrentSettings, _host.GetAllRemindersSnapshot());
            ShowSystemStatus($"Đã sao lưu thành công ra: {System.IO.Path.GetFileName(path)}");
        }
        catch (Exception ex)
        {
            ShowSystemStatus($"Lỗi sao lưu: {ex.Message}");
        }
    }

    private async void ImportBackup_Click(object? s, RoutedEventArgs e)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Chọn file sao lưu Âm Lịch (.json)",
                AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("JSON Backup") { Patterns = ["*.json"] }]
            });
            string? path = files.FirstOrDefault()?.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            var payload = LinuxSettingsService.ImportBackup(path);
            if (payload is null)
            {
                ShowSystemStatus("File sao lưu không hợp lệ.");
                return;
            }

            _host.ApplyImportedBackup(payload);
            _isCommitted = true;
            ShowSystemStatus($"Đã khôi phục cài đặt và {payload.Reminders.Count} nhắc việc!");
        }
        catch (Exception ex)
        {
            ShowSystemStatus($"Lỗi khôi phục: {ex.Message}");
        }
    }

    private void ShowSystemStatus(string msg)
    {
        SystemStatusText.Text = msg;
        SystemStatusText.IsVisible = true;
    }

    private void ResetPosition_Click(object? s, RoutedEventArgs e) => _host.ResetToDefaultPosition();

    private void ApplyButton_Click(object? s, RoutedEventArgs e)
    {
        UbuntuImeHelper.CommitPendingPreedit(WeatherCityBox);
        _draftStartup = StartupCheck.IsChecked == true;
        _draftAutoGCal = AutoGoogleCalCheck.IsChecked == true;
        _draftDndMode = DndModeCheck.IsChecked == true;
        _draftDesktopEffects = DesktopEffectsCheck.IsChecked == true;
        _draftCelebrationSound = CelebrationSoundCheck.IsChecked == true;
        _draftShowDailyProverb = ShowDailyProverbCheck.IsChecked == true;
        _host.CommitSettings(
            _draftShape, _draftDisplayMode, _draftTheme, _draftLayerMode, _draftOpacity, _draftTextOpacity,
            _draftFrameStyle, _draftFontStyle, _draftSizeScale, _draftStartup, (WeatherCityBox.Text ?? string.Empty).Trim(),
            _draftBgMode, _draftFixedBgIndex, _draftBgOpacity, _draftAlertPosition, _draftRemFilter,
            _draftCustomFolder, _draftAutoGCal, _draftDndMode, _draftDesktopEffects, _draftCelebrationSound, _draftCelebrationVolume, _draftShowDailyProverb);
        _isCommitted = true;
        Close();
    }

    private void CloseButton_Click(object? s, RoutedEventArgs e) => Close();
}
