using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AmLichDesktop.Models;
using AmLichDesktop.Services;
using WpfApplication = System.Windows.Application;
using WpfBrush = System.Windows.Media.Brush;
using WpfButton = System.Windows.Controls.Button;
using WpfKey = System.Windows.Input.Key;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace AmLichDesktop;

public partial class SettingsWindow : Window
{
    private readonly MainWindow _host;
    private readonly AppSettings _originalSnapshot;
    private readonly int _originalBgIndex;
    private bool _isSyncing = true;
    private bool _isCommitted;

    private WidgetDisplayMode _draftDisplayMode;
    private WidgetTheme _draftTheme;
    private WidgetLayerMode _draftLayerMode;
    private double _draftOpacity;
    private double _draftTextOpacity;
    private WidgetFrameStyle _draftFrameStyle;
    private WidgetShapeStyle _draftShapeStyle;
    private WidgetFontStyle _draftFontStyle;
    private WidgetSizeScale _draftSizeScale;
    private bool _draftEnableAcrylicBlur;
    private bool _draftEnableDesktopEffects;
    private bool _draftEnableCelebrationSound;
    private double _draftCelebrationVolume;
    private bool _draftWin11WidgetOnly;
    private bool _draftSnapEdges;
    private bool _draftStartup;
    private WidgetBackgroundMode _draftBgMode;
    private int _draftFixedBgIndex;
    private double _draftBgOpacity;
    private ReminderAlertPosition _draftAlertPosition;
    private ReminderViewFilter _draftReminderViewFilter;
    private string _draftCustomRemindersFolder = string.Empty;
    private bool _draftAutoOpenGoogleCalendar;
    private bool _draftShowDailyProverb;
    private bool _draftDoNotDisturbMode;
    private int _activeTabIndex;
    private int _lastThumbIndex = -1;

    public SettingsWindow(MainWindow host)
    {
        _host = host;
        _originalSnapshot = CloneSettings(_host.CurrentSettings);
        _originalBgIndex = _host.ActiveBackgroundIndex;

        InitializeComponent();

        foreach (var bg in BackgroundService.AllBackgrounds)
        {
            BgPickerCombo.Items.Add(bg.Title);
        }

        SyncFromSettings(_host.CurrentSettings);

        Loaded += (_, _) =>
        {
            ApplySmallScreenFit();
            PositionBesideHost();
        };
        SizeChanged += (_, _) => ClampVerticalInsideWorkArea();
        Closing += SettingsWindow_Closing;
    }

    private void ApplySmallScreenFit()
    {
        UpdateLayout();
        Rect wa = SystemParameters.WorkArea;
        double unscaledH = SettingsScaleTransform.ScaleY > 0.1 ? ActualHeight / SettingsScaleTransform.ScaleY : ActualHeight;
        double unscaledW = SettingsScaleTransform.ScaleX > 0.1 ? Width / SettingsScaleTransform.ScaleX : Width;
        if (unscaledH <= 10 || unscaledW <= 10) return;

        double maxH = Math.Max(420, wa.Height - 12);
        double maxW = Math.Max(520, wa.Width - 16);
        double scale = Math.Min(1.0, Math.Min(maxH / unscaledH, maxW / unscaledW));
        scale = Math.Clamp(scale, 0.78, 1.0);
        if (Math.Abs(SettingsScaleTransform.ScaleX - scale) > 0.01)
        {
            SettingsScaleTransform.ScaleX = scale;
            SettingsScaleTransform.ScaleY = scale;
            UpdateLayout();
        }
    }

    private void ClampVerticalInsideWorkArea()
    {
        if (!IsLoaded) return;
        double myHeight = ActualHeight;
        if (myHeight <= 0) return;

        Rect workArea = SystemParameters.WorkArea;
        double centerX = Left + (ActualWidth > 0 ? ActualWidth : Width) / 2.0;
        double centerY = Top + myHeight / 2.0;
        foreach (var screen in System.Windows.Forms.Screen.AllScreens)
        {
            Rect wa = Win32Helper.GetWorkAreaDip(_host, screen);
            if (wa.Contains(new System.Windows.Point(centerX, centerY)))
            {
                workArea = wa;
                break;
            }
        }

        double maxTop = Math.Max(workArea.Top, workArea.Bottom - myHeight);
        if (Top > maxTop) Top = maxTop;
        if (Top < workArea.Top) Top = workArea.Top;
    }

    private static AppSettings CloneSettings(AppSettings s) => new()
    {
        Left = s.Left,
        Top = s.Top,
        Opacity = s.Opacity,
        TextOpacity = s.TextOpacity,
        FrameStyle = s.FrameStyle,
        ShapeStyle = s.ShapeStyle,
        FontStyle = s.FontStyle,
        SizeScale = s.SizeScale,
        EnableAcrylicBlur = s.EnableAcrylicBlur,
        EnableDesktopCelebrationEffects = s.EnableDesktopCelebrationEffects,
        EnableCelebrationSound = s.EnableCelebrationSound,
        CelebrationVolume = s.CelebrationVolume,
        DoNotDisturbMode = s.DoNotDisturbMode,
        IsPositionLocked = s.IsPositionLocked,
        ShowDailyProverb = s.ShowDailyProverb,
        Win11WidgetOnlyMode = s.Win11WidgetOnlyMode,
        DisplayMode = s.DisplayMode,
        IsBlocMonthExpanded = s.IsBlocMonthExpanded,
        SnapToScreenEdges = s.SnapToScreenEdges,
        StartWithWindows = s.StartWithWindows,
        LayerMode = s.LayerMode,
        Theme = s.Theme,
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
        AutoOpenGoogleCalendarOnAdd = s.AutoOpenGoogleCalendarOnAdd
    };

    private void SettingsWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        BgThumbnailBrush.ImageSource = null;
        if (!_isCommitted)
        {
            _host.RestoreSettingsSnapshot(_originalSnapshot, _originalBgIndex);
        }
    }

    public void PositionBesideHost()
    {
        UpdateLayout();
        double myWidth = ActualWidth > 0 ? ActualWidth : Width;
        double myHeight = ActualHeight > 0 ? ActualHeight : 620;
        double hostWidth = _host.ActualWidth > 0 ? _host.ActualWidth : (!double.IsNaN(_host.Width) ? _host.Width : 388.0);

        Rect workArea = SystemParameters.WorkArea;
        double hostCenterX = _host.Left + hostWidth / 2.0;
        double hostCenterY = _host.Top + (_host.ActualHeight > 0 ? _host.ActualHeight : 400) / 2.0;

        foreach (var screen in System.Windows.Forms.Screen.AllScreens)
        {
            Rect wa = Win32Helper.GetWorkAreaDip(_host, screen);
            if (wa.Contains(new System.Windows.Point(hostCenterX, hostCenterY)))
            {
                workArea = wa;
                break;
            }
        }

        const double gap = 6;
        double targetLeft = _host.Left - myWidth + 14 - gap;
        if (targetLeft < workArea.Left + 4)
        {
            double rightOption = _host.Left + hostWidth - 14 + gap;
            targetLeft = (rightOption + myWidth <= workArea.Right - 4)
                ? rightOption
                : workArea.Left + 6;
        }
        targetLeft = Math.Clamp(targetLeft, workArea.Left + 4, Math.Max(workArea.Left + 4, workArea.Right - myWidth - 4));

        double targetTop = Math.Clamp(_host.Top, workArea.Top + 4, Math.Max(workArea.Top + 4, workArea.Bottom - myHeight - 4));
        Left = targetLeft;
        Top = targetTop;
    }

    public void SyncFromSettings(AppSettings settings)
    {
        _isSyncing = true;

        _draftDisplayMode = settings.DisplayMode;
        _draftTheme = settings.Theme;
        _draftLayerMode = settings.LayerMode;
        _draftOpacity = Math.Clamp(settings.Opacity, 0.0, 1.0);
        _draftTextOpacity = Math.Clamp(settings.TextOpacity, 0.25, 1.0);
        _draftFrameStyle = settings.FrameStyle;
        _draftShapeStyle = settings.ShapeStyle;
        _draftFontStyle = settings.FontStyle;
        _draftSizeScale = settings.SizeScale;
        _draftEnableAcrylicBlur = settings.EnableAcrylicBlur;
        _draftEnableDesktopEffects = settings.EnableDesktopCelebrationEffects;
        _draftEnableCelebrationSound = settings.EnableCelebrationSound;
        _draftCelebrationVolume = Math.Clamp(settings.CelebrationVolume, 0.10, 1.0);
        _draftWin11WidgetOnly = settings.Win11WidgetOnlyMode;
        _draftSnapEdges = settings.SnapToScreenEdges;
        _draftStartup = settings.StartWithWindows;
        _draftBgMode = settings.BackgroundMode;
        _draftFixedBgIndex = Math.Clamp(settings.FixedBackgroundIndex, 1, BackgroundService.TotalCount);
        _draftBgOpacity = Math.Clamp(settings.BackgroundOpacity, 0.15, 0.80);
        _draftAlertPosition = settings.ReminderAlertPosition;
        _draftReminderViewFilter = settings.ReminderViewFilter;
        _draftCustomRemindersFolder = settings.CustomRemindersFolder ?? string.Empty;
        _draftAutoOpenGoogleCalendar = settings.AutoOpenGoogleCalendarOnAdd;
        _draftShowDailyProverb = settings.ShowDailyProverb;
        _draftDoNotDisturbMode = settings.DoNotDisturbMode;

        AutoGoogleCalCheck.IsChecked = _draftAutoOpenGoogleCalendar;
        ShowDailyProverbCheck.IsChecked = _draftShowDailyProverb;
        DndModeCheck.IsChecked = _draftDoNotDisturbMode;
        RefreshCloudFolderUi();

        OpacitySlider.Value = _draftOpacity;
        OpacityValueText.Text = $"{(int)Math.Round(_draftOpacity * 100)}%";

        TextOpacitySlider.Value = _draftTextOpacity;
        TextOpacityValueText.Text = $"{(int)Math.Round(_draftTextOpacity * 100)}%";

        BgOpacitySlider.Value = _draftBgOpacity;
        BgOpacityValueText.Text = $"{(int)Math.Round(_draftBgOpacity * 100)}%";
        BgPickerCombo.SelectedIndex = _draftFixedBgIndex - 1;

        WeatherCityBox.Text = settings.WeatherCity ?? string.Empty;
        WeatherCityPlaceholder.Visibility = string.IsNullOrEmpty(WeatherCityBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;

        UpdateResolvedLocationStatus(settings.WeatherResolvedLocation);

        AcrylicBlurCheck.IsEnabled = true;
        AcrylicBlurCheck.IsChecked = _draftEnableAcrylicBlur;

        Win11WidgetOnlyCheck.IsEnabled = true;
        Win11WidgetOnlyCheck.IsChecked = _draftWin11WidgetOnly;
        SnapEdgesCheck.IsChecked = _draftSnapEdges;
        AutoUpdateCheck.IsChecked = settings.AutoCheckUpdates;
        AuthorVersionText.Text = $"{UpdateService.GetCurrentVersionDisplay()} · Tác giả: hophuonglam@outlook.com";
        StartupCheck.IsChecked = _draftStartup;
        DesktopEffectsCheck.IsChecked = _draftEnableDesktopEffects;
        CelebrationSoundCheck.IsChecked = _draftEnableCelebrationSound;
        CelebrationVolumeSlider.Value = _draftCelebrationVolume;
        CelebrationVolumeValueText.Text = $"{(int)Math.Round(_draftCelebrationVolume * 100)}%";
        CelebrationAudioSection.Visibility = _draftEnableDesktopEffects ? Visibility.Visible : Visibility.Collapsed;
        CelebrationVolumePanel.Visibility = _draftEnableCelebrationSound ? Visibility.Visible : Visibility.Collapsed;

        ApplyActiveTabVisuals();
        RefreshDraftVisuals();
        _isSyncing = false;
    }

    private void ApplyActiveTabVisuals()
    {
        TabLayoutPanel.Visibility = _activeTabIndex == 0 ? Visibility.Visible : Visibility.Collapsed;
        TabThemePanel.Visibility = _activeTabIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
        TabReminderPanel.Visibility = _activeTabIndex == 2 ? Visibility.Visible : Visibility.Collapsed;
        TabSystemPanel.Visibility = _activeTabIndex == 3 ? Visibility.Visible : Visibility.Collapsed;

        SetChoiceButtonState(TabLayoutBtn, _activeTabIndex == 0);
        SetChoiceButtonState(TabThemeBtn, _activeTabIndex == 1);
        SetChoiceButtonState(TabReminderBtn, _activeTabIndex == 2);
        SetChoiceButtonState(TabSystemBtn, _activeTabIndex == 3);
    }

    private void TabLayout_Click(object sender, RoutedEventArgs e) { _activeTabIndex = 0; ApplyActiveTabVisuals(); }
    private void TabTheme_Click(object sender, RoutedEventArgs e) { _activeTabIndex = 1; ApplyActiveTabVisuals(); }
    private void TabReminder_Click(object sender, RoutedEventArgs e) { _activeTabIndex = 2; ApplyActiveTabVisuals(); }
    private void TabSystem_Click(object sender, RoutedEventArgs e) { _activeTabIndex = 3; ApplyActiveTabVisuals(); }

    public void UpdateResolvedLocationStatus(string? resolvedLocation)
    {
        WeatherCurrentStatusText.Text = !string.IsNullOrWhiteSpace(resolvedLocation)
            ? $"Vị trí đang dùng: {resolvedLocation}"
            : "Vị trí đang dùng: Tự động định vị theo Windows";
    }

    private void SetChoiceButtonState(WpfButton btn, bool isActive)
    {
        btn.Background = (WpfBrush)WpfApplication.Current.Resources[isActive ? "AccentSoftBrush" : "HeaderBgBrush"];
        btn.BorderBrush = (WpfBrush)WpfApplication.Current.Resources[isActive ? "AccentGoldBrush" : "WidgetBorderBrush"];
        btn.BorderThickness = new Thickness(isActive ? 1.5 : 1.0);
    }

    private void RefreshDraftVisuals()
    {
        bool isCircle = _draftShapeStyle == WidgetShapeStyle.CircularMedallion;
        bool isCompactCustomShape = isCircle || _draftShapeStyle is WidgetShapeStyle.TearOffBloc or WidgetShapeStyle.VerticalScroll or WidgetShapeStyle.MoonPhase;

        // Context-aware Display Mode buttons: Circular & Cultural shapes support Gọn & Thời tiết cleanly!
        ModeHoangDaoBtn.Visibility = isCompactCustomShape ? Visibility.Collapsed : Visibility.Visible;
        ModeFullBtn.Visibility = isCompactCustomShape ? Visibility.Collapsed : Visibility.Visible;
        DisplayModeGrid.Columns = isCompactCustomShape ? 2 : 4;

        SetChoiceButtonState(ModeClockBtn, _draftDisplayMode == WidgetDisplayMode.ClockAndReminders);
        SetChoiceButtonState(ModeHoangDaoBtn, _draftDisplayMode == WidgetDisplayMode.AuspiciousInfo);
        SetChoiceButtonState(ModeWeatherBtn, isCompactCustomShape
            ? _draftDisplayMode != WidgetDisplayMode.ClockAndReminders
            : _draftDisplayMode == WidgetDisplayMode.ClockRemindersAndWeather);
        SetChoiceButtonState(ModeFullBtn, _draftDisplayMode == WidgetDisplayMode.FullCalendar);

        SetChoiceButtonState(ShapeRectBtn, _draftShapeStyle is WidgetShapeStyle.Rectangle or WidgetShapeStyle.ArchDome);
        SetChoiceButtonState(ShapeOctagonBtn, _draftShapeStyle == WidgetShapeStyle.OctagonChamfer);
        SetChoiceButtonState(ShapeWideBtn, _draftShapeStyle == WidgetShapeStyle.HorizontalWide);
        SetChoiceButtonState(ShapeCircleBtn, isCircle);
        SetChoiceButtonState(ShapeBlocBtn, _draftShapeStyle == WidgetShapeStyle.TearOffBloc);
        SetChoiceButtonState(ShapeScrollBtn, _draftShapeStyle == WidgetShapeStyle.VerticalScroll);
        SetChoiceButtonState(ShapeMoonBtn, _draftShapeStyle == WidgetShapeStyle.MoonPhase);

        // Hide Weather Location card automatically when active mode doesn't display weather (Gọn / Hoàng đạo)
        bool usesWeather = isCompactCustomShape
            ? _draftDisplayMode != WidgetDisplayMode.ClockAndReminders
            : _draftDisplayMode is WidgetDisplayMode.ClockRemindersAndWeather or WidgetDisplayMode.FullCalendar;
        WeatherLocationCard.Visibility = usesWeather ? Visibility.Visible : Visibility.Collapsed;

        // Context-aware Daily Proverb toggle: shown ONLY on shapes that have a proverb card
        // (Đứng, Bát giác, Ngang, Xé Bloc, Tuần Trăng); completely hidden on Hình Tròn & Cuốn Thư Dọc!
        bool supportsProverbToggle = _draftShapeStyle is WidgetShapeStyle.Rectangle
            or WidgetShapeStyle.ArchDome
            or WidgetShapeStyle.OctagonChamfer
            or WidgetShapeStyle.HorizontalWide
            or WidgetShapeStyle.TearOffBloc
            or WidgetShapeStyle.MoonPhase;
        ShowDailyProverbCheck.Visibility = supportsProverbToggle ? Visibility.Visible : Visibility.Collapsed;
        if (supportsProverbToggle)
        {
            ShowDailyProverbCheck.Content = _draftShapeStyle switch
            {
                WidgetShapeStyle.HorizontalWide => "Hiện Ca dao – Tục ngữ (phía trên Nhắc việc)",
                WidgetShapeStyle.TearOffBloc => "Hiện Ca dao – Tục ngữ trên tờ lịch Bloc",
                WidgetShapeStyle.MoonPhase => "Hiện Ca dao – Tục ngữ (phía trên Thời tiết)",
                _ => "Hiện Ca dao – Tục ngữ (phía trên Thời tiết)"
            };
        }

        // "Vuông" frame style doesn't apply to Circular Medallion — disable cleanly so grid stays neat
        FrameSharpBtn.IsEnabled = !isCircle;
        FrameSharpBtn.Opacity = isCircle ? 0.32 : 1.0;
        FrameSharpBtn.ToolTip = isCircle
            ? "Kiểu khung Vuông không áp dụng cho lịch Hình Tròn"
            : "Góc bo sắc gọn phong cách lịch để bàn tối giản";

        ModeDescText.Text = _draftShapeStyle switch
        {
            WidgetShapeStyle.CircularMedallion => _draftDisplayMode == WidgetDisplayMode.ClockAndReminders
                ? "Tròn · Gọn: Đồng hồ kim số La Mã, Dương/Âm lịch & Nhắc việc trong vòng tròn."
                : "Tròn · Thời tiết: Đồng hồ kim số La Mã, Dương/Âm lịch, Thời tiết & Nhắc việc.",
            WidgetShapeStyle.TearOffBloc => _draftDisplayMode == WidgetDisplayMode.ClockAndReminders
                ? "Lịch Xé Bloc · Gọn: Gáy đồng bộ khung, lịch tuần T2–CN, hiệu ứng lật tờ & Nhắc việc."
                : "Lịch Xé Bloc · Thời tiết: Gáy đồng bộ khung, lịch tuần T2–CN, Thời tiết & Nhắc việc.",
            WidgetShapeStyle.VerticalScroll => _draftDisplayMode == WidgetDisplayMode.ClockAndReminders
                ? "Cuốn Thư Dọc · Gọn: Trục tranh thư pháp mảnh gọn sát mép màn hình & Nhắc việc."
                : "Cuốn Thư Dọc · Thời tiết: Trục tranh thư pháp mảnh gọn kèm Thời tiết & Nhắc việc.",
            WidgetShapeStyle.MoonPhase => _draftDisplayMode == WidgetDisplayMode.ClockAndReminders
                ? "Tuần Trăng · Gọn: Pha Mặt Trăng thiên văn thực tế, đếm ngược Rằm/Mùng 1 & Nhắc việc."
                : "Tuần Trăng · Thời tiết: Pha Mặt Trăng thiên văn, đếm ngược Rằm/Mùng 1, Thời tiết & Nhắc việc.",
            _ => _draftDisplayMode switch
            {
                WidgetDisplayMode.ClockAndReminders => "Gọn: Dương/Âm lịch, Đồng hồ ngày giờ & Nhắc việc (mở lịch tháng bằng nút ▾).",
                WidgetDisplayMode.AuspiciousInfo => "Hoàng đạo: Dương/Âm lịch, Mệnh ngày, Giờ hoàng đạo, Tuổi xung & Nhắc việc.",
                WidgetDisplayMode.ClockRemindersAndWeather => "Thời tiết: Dương/Âm lịch, Đồng hồ, Thời tiết trực tiếp & Nhắc việc.",
                WidgetDisplayMode.FullCalendar => "Đầy đủ: Dương/Âm lịch, Đồng hồ, Thời tiết, Hoàng đạo, Lịch tháng & Nhắc việc.",
                _ => string.Empty
            }
        };

        SetChoiceButtonState(BgNoneBtn, _draftBgMode == WidgetBackgroundMode.None);
        SetChoiceButtonState(BgRandomBtn, _draftBgMode == WidgetBackgroundMode.Random);
        SetChoiceButtonState(BgFixedBtn, _draftBgMode == WidgetBackgroundMode.Fixed);

        bool hasBg = _draftBgMode != WidgetBackgroundMode.None;
        BgActiveControlsGrid.Visibility = hasBg ? Visibility.Visible : Visibility.Collapsed;
        BgRandomRow.Visibility = _draftBgMode == WidgetBackgroundMode.Random ? Visibility.Visible : Visibility.Collapsed;
        BgFixedRow.Visibility = _draftBgMode == WidgetBackgroundMode.Fixed ? Visibility.Visible : Visibility.Collapsed;
        BgStrengthPanel.Visibility = hasBg ? Visibility.Visible : Visibility.Collapsed;

        int previewBgIdx = _draftBgMode == WidgetBackgroundMode.Fixed
            ? _draftFixedBgIndex
            : _host.ActiveBackgroundIndex;
        var activeBg = BackgroundService.GetByIndex(previewBgIdx);
        BgRandomCurrentText.Text = $"Đang hiện: {activeBg.Title}";

        if (hasBg && _lastThumbIndex != activeBg.Index)
        {
            BgThumbnailBrush.ImageSource = BackgroundService.LoadBitmap(activeBg.Index, decodePixelWidth: 120);
            _lastThumbIndex = activeBg.Index;
        }

        SetChoiceButtonState(ThemeDarkBtn, _draftTheme == WidgetTheme.DarkGlass);
        SetChoiceButtonState(ThemeLightBtn, _draftTheme == WidgetTheme.LightPaper);
        SetChoiceButtonState(ThemeRedBtn, _draftTheme == WidgetTheme.TraditionalRed);
        SetChoiceButtonState(ThemeJadeBtn, _draftTheme == WidgetTheme.JadeNight);
        SetChoiceButtonState(ThemeGreenBtn, _draftTheme == WidgetTheme.VanNienGreen);
        SetChoiceButtonState(ThemeLacquerBtn, _draftTheme == WidgetTheme.LacquerGold);
        SetChoiceButtonState(ThemeMistyBtn, _draftTheme == WidgetTheme.MistySky);

        SetChoiceButtonState(FrameModernBtn, _draftFrameStyle == WidgetFrameStyle.ModernGlass);
        SetChoiceButtonState(FrameBorderlessBtn, _draftFrameStyle == WidgetFrameStyle.Borderless);
        SetChoiceButtonState(FrameClassicBtn, _draftFrameStyle == WidgetFrameStyle.ClassicDouble);
        SetChoiceButtonState(FrameGoldBtn, _draftFrameStyle == WidgetFrameStyle.GoldGlow);
        SetChoiceButtonState(FrameSharpBtn, _draftFrameStyle == WidgetFrameStyle.SharpMinimal);
        SetChoiceButtonState(FrameLongevityBtn, _draftFrameStyle == WidgetFrameStyle.ClassicLongevity);
        SetChoiceButtonState(FrameLotusBtn, _draftFrameStyle == WidgetFrameStyle.ClassicLotus);
        SetChoiceButtonState(FrameDongSonBtn, _draftFrameStyle == WidgetFrameStyle.ClassicDongSon);
        SetChoiceButtonState(FrameBambooBtn, _draftFrameStyle == WidgetFrameStyle.ClassicBamboo);
        SetChoiceButtonState(FrameImperialBtn, _draftFrameStyle == WidgetFrameStyle.ClassicImperial);
        SetChoiceButtonState(FrameCloudBtn, _draftFrameStyle == WidgetFrameStyle.ClassicCloud);
        SetChoiceButtonState(FrameCoinBtn, _draftFrameStyle == WidgetFrameStyle.ClassicCoin);
        SetChoiceButtonState(FrameApricotBtn, _draftFrameStyle == WidgetFrameStyle.ClassicApricot);
        SetChoiceButtonState(FrameScrollBtn, _draftFrameStyle == WidgetFrameStyle.ClassicScroll);
        SetChoiceButtonState(FrameLacqueredBtn, _draftFrameStyle == WidgetFrameStyle.ClassicLacquered);

        SetChoiceButtonState(FontModernBtn, _draftFontStyle == WidgetFontStyle.Modern);
        SetChoiceButtonState(FontSerifBtn, _draftFontStyle == WidgetFontStyle.ClassicSerif);
        SetChoiceButtonState(FontSleekBtn, _draftFontStyle == WidgetFontStyle.SleekLight);

        SetChoiceButtonState(SizeSmallBtn, _draftSizeScale == WidgetSizeScale.Small);
        SetChoiceButtonState(SizeMediumBtn, _draftSizeScale == WidgetSizeScale.Medium);
        SetChoiceButtonState(SizeLargeBtn, _draftSizeScale == WidgetSizeScale.Large);

        SetChoiceButtonState(LayerDesktopBtn, _draftLayerMode == WidgetLayerMode.DesktopBottom);
        SetChoiceButtonState(LayerNormalBtn, _draftLayerMode == WidgetLayerMode.Normal);
        SetChoiceButtonState(LayerTopBtn, _draftLayerMode == WidgetLayerMode.AlwaysOnTop);

        SetChoiceButtonState(AlertCenterBtn, _draftAlertPosition == ReminderAlertPosition.CenterScreen);
        SetChoiceButtonState(AlertCornerBtn, _draftAlertPosition == ReminderAlertPosition.BottomRightCorner);

        SetChoiceButtonState(RemViewDayBtn, _draftReminderViewFilter == ReminderViewFilter.ByDay);
        SetChoiceButtonState(RemViewWeekBtn, _draftReminderViewFilter == ReminderViewFilter.ByWeek);
        SetChoiceButtonState(RemViewAllBtn, _draftReminderViewFilter == ReminderViewFilter.All);

        CelebrationAudioSection.Visibility = _draftEnableDesktopEffects ? Visibility.Visible : Visibility.Collapsed;
        CelebrationVolumePanel.Visibility = _draftEnableCelebrationSound ? Visibility.Visible : Visibility.Collapsed;

        ApplyActiveTabVisuals();
        RefreshCloudFolderUi();
    }

    private void PushLivePreview()
    {
        _host.PreviewSettings(
            displayMode: _draftDisplayMode,
            theme: _draftTheme,
            layerMode: _draftLayerMode,
            opacity: _draftOpacity,
            textOpacity: _draftTextOpacity,
            frameStyle: _draftFrameStyle,
            shapeStyle: _draftShapeStyle,
            fontStyle: _draftFontStyle,
            sizeScale: _draftSizeScale,
            enableAcrylicBlur: _draftEnableAcrylicBlur,
            enableDesktopEffects: _draftEnableDesktopEffects,
            enableCelebrationSound: _draftEnableCelebrationSound,
            celebrationVolume: _draftCelebrationVolume,
            win11WidgetOnly: _draftWin11WidgetOnly,
            snapEdges: _draftSnapEdges,
            backgroundMode: _draftBgMode,
            fixedBackgroundIndex: _draftFixedBgIndex,
            backgroundOpacity: _draftBgOpacity,
            alertPosition: _draftAlertPosition,
            reminderViewFilter: _draftReminderViewFilter,
            showDailyProverb: _draftShowDailyProverb,
            doNotDisturbMode: _draftDoNotDisturbMode);
        RefreshDraftVisuals();
    }

    public void FocusWeatherInput()
    {
        WeatherCityBox.Focus();
        WeatherCityBox.SelectAll();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            try { DragMove(); } catch (InvalidOperationException) { }
        }
    }

    private void ModeClock_Click(object sender, RoutedEventArgs e) { _draftDisplayMode = WidgetDisplayMode.ClockAndReminders; PushLivePreview(); }
    private void ModeHoangDao_Click(object sender, RoutedEventArgs e) { _draftDisplayMode = WidgetDisplayMode.AuspiciousInfo; PushLivePreview(); }
    private void ModeWeather_Click(object sender, RoutedEventArgs e) { _draftDisplayMode = WidgetDisplayMode.ClockRemindersAndWeather; PushLivePreview(); }
    private void ModeFull_Click(object sender, RoutedEventArgs e) { _draftDisplayMode = WidgetDisplayMode.FullCalendar; PushLivePreview(); }

    private void ShapeRect_Click(object sender, RoutedEventArgs e) { _draftShapeStyle = WidgetShapeStyle.Rectangle; PushLivePreview(); }
    private void ShapeOctagon_Click(object sender, RoutedEventArgs e) { _draftShapeStyle = WidgetShapeStyle.OctagonChamfer; PushLivePreview(); }
    private void ShapeWide_Click(object sender, RoutedEventArgs e) { _draftShapeStyle = WidgetShapeStyle.HorizontalWide; PushLivePreview(); }
    private void ShapeCircle_Click(object sender, RoutedEventArgs e)
    {
        _draftShapeStyle = WidgetShapeStyle.CircularMedallion;
        // Automatically adapt incompatible mode / frame when switching to Circular Medallion
        if (_draftDisplayMode is WidgetDisplayMode.FullCalendar or WidgetDisplayMode.AuspiciousInfo)
        {
            _draftDisplayMode = WidgetDisplayMode.ClockRemindersAndWeather;
        }
        if (_draftFrameStyle == WidgetFrameStyle.SharpMinimal)
        {
            _draftFrameStyle = WidgetFrameStyle.ModernGlass;
        }
        PushLivePreview();
    }

    private void SelectCulturalShape(WidgetShapeStyle shape)
    {
        _draftShapeStyle = shape;
        if (_draftDisplayMode is WidgetDisplayMode.FullCalendar or WidgetDisplayMode.AuspiciousInfo)
        {
            _draftDisplayMode = WidgetDisplayMode.ClockRemindersAndWeather;
        }
        PushLivePreview();
    }

    private void ShapeBloc_Click(object sender, RoutedEventArgs e) => SelectCulturalShape(WidgetShapeStyle.TearOffBloc);
    private void ShapeScroll_Click(object sender, RoutedEventArgs e) => SelectCulturalShape(WidgetShapeStyle.VerticalScroll);
    private void ShapeMoon_Click(object sender, RoutedEventArgs e) => SelectCulturalShape(WidgetShapeStyle.MoonPhase);

    private void ShowDailyProverbCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        _draftShowDailyProverb = ShowDailyProverbCheck.IsChecked == true;
        PushLivePreview();
    }

    // --- 30 Vietnamese Heritage Backgrounds ---

    private void BgNone_Click(object sender, RoutedEventArgs e) { _draftBgMode = WidgetBackgroundMode.None; PushLivePreview(); }
    private void BgRandom_Click(object sender, RoutedEventArgs e) { _draftBgMode = WidgetBackgroundMode.Random; PushLivePreview(); }
    private void BgFixed_Click(object sender, RoutedEventArgs e) { _draftBgMode = WidgetBackgroundMode.Fixed; PushLivePreview(); }

    private void ShuffleBg_Click(object sender, RoutedEventArgs e)
    {
        _draftBgMode = WidgetBackgroundMode.Random;
        int picked = _host.ShuffleBackgroundPreview();
        BgRandomCurrentText.Text = $"Đang hiện: {BackgroundService.GetByIndex(picked).Title}";
        RefreshDraftVisuals();
    }

    private void PrevBg_Click(object sender, RoutedEventArgs e)
    {
        _draftFixedBgIndex = _draftFixedBgIndex <= 1 ? BackgroundService.TotalCount : _draftFixedBgIndex - 1;
        _isSyncing = true;
        BgPickerCombo.SelectedIndex = _draftFixedBgIndex - 1;
        _isSyncing = false;
        _draftBgMode = WidgetBackgroundMode.Fixed;
        PushLivePreview();
    }

    private void NextBg_Click(object sender, RoutedEventArgs e)
    {
        _draftFixedBgIndex = _draftFixedBgIndex >= BackgroundService.TotalCount ? 1 : _draftFixedBgIndex + 1;
        _isSyncing = true;
        BgPickerCombo.SelectedIndex = _draftFixedBgIndex - 1;
        _isSyncing = false;
        _draftBgMode = WidgetBackgroundMode.Fixed;
        PushLivePreview();
    }

    private void BgPickerCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isSyncing || BgPickerCombo.SelectedIndex < 0) return;
        _draftFixedBgIndex = BgPickerCombo.SelectedIndex + 1;
        _draftBgMode = WidgetBackgroundMode.Fixed;
        PushLivePreview();
    }

    private void BgOpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isSyncing || BgOpacityValueText is null || _host is null) return;
        _draftBgOpacity = Math.Clamp(e.NewValue, 0.15, 0.80);
        BgOpacityValueText.Text = $"{(int)Math.Round(_draftBgOpacity * 100)}%";
        PushLivePreview();
    }

    // --- Theme, Opacity & Layer ---

    private void ThemeDark_Click(object sender, RoutedEventArgs e) { _draftTheme = WidgetTheme.DarkGlass; PushLivePreview(); }
    private void ThemeLight_Click(object sender, RoutedEventArgs e) { _draftTheme = WidgetTheme.LightPaper; PushLivePreview(); }
    private void ThemeRed_Click(object sender, RoutedEventArgs e) { _draftTheme = WidgetTheme.TraditionalRed; PushLivePreview(); }
    private void ThemeJade_Click(object sender, RoutedEventArgs e) { _draftTheme = WidgetTheme.JadeNight; PushLivePreview(); }
    private void ThemeGreen_Click(object sender, RoutedEventArgs e) { _draftTheme = WidgetTheme.VanNienGreen; PushLivePreview(); }
    private void ThemeLacquer_Click(object sender, RoutedEventArgs e) { _draftTheme = WidgetTheme.LacquerGold; PushLivePreview(); }
    private void ThemeMisty_Click(object sender, RoutedEventArgs e) { _draftTheme = WidgetTheme.MistySky; PushLivePreview(); }

    private void FrameModern_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ModernGlass; PushLivePreview(); }
    private void FrameBorderless_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.Borderless; PushLivePreview(); }
    private void FrameClassic_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicDouble; PushLivePreview(); }
    private void FrameGold_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.GoldGlow; PushLivePreview(); }
    private void FrameSharp_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.SharpMinimal; PushLivePreview(); }
    private void FrameLongevity_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicLongevity; PushLivePreview(); }
    private void FrameLotus_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicLotus; PushLivePreview(); }
    private void FrameDongSon_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicDongSon; PushLivePreview(); }
    private void FrameBamboo_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicBamboo; PushLivePreview(); }
    private void FrameImperial_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicImperial; PushLivePreview(); }
    private void FrameCloud_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicCloud; PushLivePreview(); }
    private void FrameCoin_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicCoin; PushLivePreview(); }
    private void FrameApricot_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicApricot; PushLivePreview(); }
    private void FrameScroll_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicScroll; PushLivePreview(); }
    private void FrameLacquered_Click(object sender, RoutedEventArgs e) { _draftFrameStyle = WidgetFrameStyle.ClassicLacquered; PushLivePreview(); }

    private void FontModern_Click(object sender, RoutedEventArgs e) { _draftFontStyle = WidgetFontStyle.Modern; PushLivePreview(); }
    private void FontSerif_Click(object sender, RoutedEventArgs e) { _draftFontStyle = WidgetFontStyle.ClassicSerif; PushLivePreview(); }
    private void FontSleek_Click(object sender, RoutedEventArgs e) { _draftFontStyle = WidgetFontStyle.SleekLight; PushLivePreview(); }

    private void SizeSmall_Click(object sender, RoutedEventArgs e) { _draftSizeScale = WidgetSizeScale.Small; PushLivePreview(); }
    private void SizeMedium_Click(object sender, RoutedEventArgs e) { _draftSizeScale = WidgetSizeScale.Medium; PushLivePreview(); }
    private void SizeLarge_Click(object sender, RoutedEventArgs e) { _draftSizeScale = WidgetSizeScale.Large; PushLivePreview(); }

    private void AcrylicBlurCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        _draftEnableAcrylicBlur = AcrylicBlurCheck.IsChecked == true;
        PushLivePreview();
    }

    private void LayerDesktop_Click(object sender, RoutedEventArgs e)
    {
        _draftLayerMode = WidgetLayerMode.DesktopBottom;
        PushLivePreview();
    }

    private void LayerNormal_Click(object sender, RoutedEventArgs e)
    {
        _draftLayerMode = WidgetLayerMode.Normal;
        _draftWin11WidgetOnly = false;
        _isSyncing = true;
        Win11WidgetOnlyCheck.IsChecked = false;
        _isSyncing = false;
        PushLivePreview();
    }

    private void RemViewDay_Click(object sender, RoutedEventArgs e)
    {
        _draftReminderViewFilter = ReminderViewFilter.ByDay;
        PushLivePreview();
    }

    private void RemViewWeek_Click(object sender, RoutedEventArgs e)
    {
        _draftReminderViewFilter = ReminderViewFilter.ByWeek;
        PushLivePreview();
    }

    private void RemViewAll_Click(object sender, RoutedEventArgs e)
    {
        _draftReminderViewFilter = ReminderViewFilter.All;
        PushLivePreview();
    }

    private void AlertCenter_Click(object sender, RoutedEventArgs e)
    {
        _draftAlertPosition = ReminderAlertPosition.CenterScreen;
        PushLivePreview();
    }

    private void AlertCorner_Click(object sender, RoutedEventArgs e)
    {
        _draftAlertPosition = ReminderAlertPosition.BottomRightCorner;
        PushLivePreview();
    }

    private void TestReminderAlert_Click(object sender, RoutedEventArgs e)
    {
        _host.ShowPreviewReminderAlert(_draftAlertPosition);
    }

    private void LayerTop_Click(object sender, RoutedEventArgs e)
    {
        _draftLayerMode = WidgetLayerMode.AlwaysOnTop;
        _draftWin11WidgetOnly = false;
        _isSyncing = true;
        Win11WidgetOnlyCheck.IsChecked = false;
        _isSyncing = false;
        PushLivePreview();
    }

    private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isSyncing || OpacityValueText is null || _host is null) return;
        _draftOpacity = Math.Clamp(e.NewValue, 0.0, 1.0);
        OpacityValueText.Text = $"{(int)Math.Round(_draftOpacity * 100)}%";
        PushLivePreview();
    }

    private void TextOpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isSyncing || TextOpacityValueText is null || _host is null) return;
        _draftTextOpacity = Math.Clamp(e.NewValue, 0.25, 1.0);
        TextOpacityValueText.Text = $"{(int)Math.Round(_draftTextOpacity * 100)}%";
        PushLivePreview();
    }

    private void WeatherCityBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (WeatherCityPlaceholder is null || WeatherCityBox is null) return;
        WeatherCityPlaceholder.Visibility = string.IsNullOrEmpty(WeatherCityBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void WeatherCityBox_KeyDown(object sender, WpfKeyEventArgs e)
    {
        if (e.Key == WpfKey.Enter)
        {
            if (_draftDisplayMode is not (WidgetDisplayMode.ClockRemindersAndWeather or WidgetDisplayMode.FullCalendar))
                _draftDisplayMode = WidgetDisplayMode.ClockRemindersAndWeather;
            PushLivePreview();
            _host.PreviewWeatherCity(WeatherCityBox.Text.Trim());
            e.Handled = true;
        }
    }

    private void DetectCurrentLocation_Click(object sender, RoutedEventArgs e)
    {
        _isSyncing = true;
        WeatherCityBox.Clear();
        WeatherCityPlaceholder.Visibility = Visibility.Visible;
        _isSyncing = false;

        if (_draftDisplayMode is not (WidgetDisplayMode.ClockRemindersAndWeather or WidgetDisplayMode.FullCalendar))
            _draftDisplayMode = WidgetDisplayMode.ClockRemindersAndWeather;
        PushLivePreview();
        WeatherCurrentStatusText.Text = "Đang định vị vị trí hiện tại...";
        _host.PreviewDetectCurrentLocation();
    }

    private void Win11WidgetOnlyCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        _draftWin11WidgetOnly = Win11WidgetOnlyCheck.IsChecked == true;
        if (_draftWin11WidgetOnly)
        {
            _draftLayerMode = WidgetLayerMode.DesktopBottom;
        }
        PushLivePreview();
    }

    private void SnapEdgesCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        _draftSnapEdges = SnapEdgesCheck.IsChecked == true;
        PushLivePreview();
    }

    private void StartupCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        _draftStartup = StartupCheck.IsChecked == true;
    }

    private void DesktopEffectsCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        _draftEnableDesktopEffects = DesktopEffectsCheck.IsChecked == true;
        CelebrationAudioSection.Visibility = _draftEnableDesktopEffects ? Visibility.Visible : Visibility.Collapsed;
        if (!_draftEnableDesktopEffects) _host.StopDesktopCelebration();
        PushLivePreview();
    }

    private void DndModeCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        _draftDoNotDisturbMode = DndModeCheck.IsChecked == true;
        if (_draftDoNotDisturbMode) _host.StopDesktopCelebration();
        PushLivePreview();
    }

    private void CelebrationSoundCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        _draftEnableCelebrationSound = CelebrationSoundCheck.IsChecked == true;
        CelebrationVolumePanel.Visibility = _draftEnableCelebrationSound ? Visibility.Visible : Visibility.Collapsed;
        PushLivePreview();
    }

    private void CelebrationVolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isSyncing || CelebrationVolumeValueText is null || _host is null) return;
        _draftCelebrationVolume = Math.Clamp(e.NewValue, 0.10, 1.0);
        CelebrationVolumeValueText.Text = $"{(int)Math.Round(_draftCelebrationVolume * 100)}%";
        PushLivePreview();
    }

    private void ExportBackup_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Sao lưu cấu hình & nhắc việc Âm Lịch Desktop",
            Filter = "File sao lưu JSON (*.json)|*.json",
            FileName = $"AmLichDesktop-Backup-{DateTime.Now:yyyyMMdd}.json"
        };
        if (dialog.ShowDialog(this) == true)
        {
            var (ok, msg) = _host.ExportBackupToFile(dialog.FileName);
            System.Windows.MessageBox.Show(this, msg, "Sao lưu dữ liệu", MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
    }

    private void ImportBackup_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Khôi phục cấu hình & nhắc việc từ bản sao lưu",
            Filter = "File sao lưu JSON (*.json)|*.json"
        };
        if (dialog.ShowDialog(this) == true)
        {
            var (ok, msg) = _host.ImportBackupFromFile(dialog.FileName);
            if (ok) _isCommitted = true;
            System.Windows.MessageBox.Show(this, msg, "Khôi phục dữ liệu", MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
    }

    private void PreviewTetEffect_Click(object sender, RoutedEventArgs e) =>
        _host.TriggerDesktopCelebration(DesktopCelebrationMode.TetFireworks, 15.0);

    private void Preview30AprilEffect_Click(object sender, RoutedEventArgs e) =>
        _host.TriggerDesktopCelebration(DesktopCelebrationMode.Reunification30AprilFireworks, 15.0);

    private void PreviewMidAutumnEffect_Click(object sender, RoutedEventArgs e) =>
        _host.TriggerDesktopCelebration(DesktopCelebrationMode.MidAutumnMoonLanterns, 15.0);

    private void PreviewChristmasEffect_Click(object sender, RoutedEventArgs e) =>
        _host.TriggerDesktopCelebration(DesktopCelebrationMode.ChristmasSnowfall, 15.0);

    private void StopDesktopEffect_Click(object sender, RoutedEventArgs e) =>
        _host.StopDesktopCelebration(smooth: true);

    private void RefreshCloudFolderUi()
    {
        bool isAppFolder = string.IsNullOrWhiteSpace(_draftCustomRemindersFolder);
        bool isGDrive = !isAppFolder && _draftCustomRemindersFolder.Contains("Drive", StringComparison.OrdinalIgnoreCase)
                                     && !_draftCustomRemindersFolder.Contains("OneDrive", StringComparison.OrdinalIgnoreCase);
        bool isOneDrive = !isAppFolder && _draftCustomRemindersFolder.Contains("OneDrive", StringComparison.OrdinalIgnoreCase);

        SetChoiceButtonState(FolderAppBtn, isAppFolder);
        SetChoiceButtonState(FolderGDriveBtn, isGDrive);
        SetChoiceButtonState(FolderOneDriveBtn, isOneDrive);

        CloudFolderStatusText.Text = isAppFolder
            ? "Đang lưu tại: Thư mục ứng dụng"
            : $"Đang lưu tại: {_draftCustomRemindersFolder}";
    }

    private void UseAppFolder_Click(object sender, RoutedEventArgs e)
    {
        _draftCustomRemindersFolder = string.Empty;
        RefreshCloudFolderUi();
    }

    private void UseGoogleDriveFolder_Click(object sender, RoutedEventArgs e)
    {
        string? detected = CloudSyncHelper.DetectGoogleDriveFolder();
        if (!string.IsNullOrWhiteSpace(detected))
        {
            _draftCustomRemindersFolder = detected;
            RefreshCloudFolderUi();
            return;
        }

        var choice = System.Windows.MessageBox.Show(
            this,
            "Chưa tìm thấy thư mục Google Drive trên máy.\nBạn có muốn tự chọn thư mục lưu trữ để đồng bộ không?",
            "Chọn thư mục Google Drive",
            MessageBoxButton.YesNo,
            MessageBoxImage.Information);

        if (choice == MessageBoxResult.Yes)
        {
            BrowseForSyncFolder();
        }
    }

    private void UseOneDriveFolder_Click(object sender, RoutedEventArgs e)
    {
        string? detected = CloudSyncHelper.DetectOneDriveFolder();
        if (!string.IsNullOrWhiteSpace(detected))
        {
            _draftCustomRemindersFolder = detected;
            RefreshCloudFolderUi();
            return;
        }

        BrowseForSyncFolder();
    }

    private void BrowseCloudFolder_Click(object sender, RoutedEventArgs e) => BrowseForSyncFolder();

    private void BrowseForSyncFolder()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Chọn thư mục lưu file reminders.json (ví dụ thư mục Google Drive hoặc OneDrive để tự đồng bộ nhiều máy)",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true
        };

        if (!string.IsNullOrWhiteSpace(_draftCustomRemindersFolder) && System.IO.Directory.Exists(_draftCustomRemindersFolder))
        {
            dialog.SelectedPath = _draftCustomRemindersFolder;
        }

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK &&
            !string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            _draftCustomRemindersFolder = dialog.SelectedPath;
            RefreshCloudFolderUi();
        }
    }

    private void AutoGoogleCalCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        _draftAutoOpenGoogleCalendar = AutoGoogleCalCheck.IsChecked == true;
    }

    private void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        string cityInput = WeatherCityBox.Text.Trim();
        _host.CommitSettings(
            displayMode: _draftDisplayMode,
            theme: _draftTheme,
            layerMode: _draftLayerMode,
            opacity: _draftOpacity,
            textOpacity: _draftTextOpacity,
            frameStyle: _draftFrameStyle,
            shapeStyle: _draftShapeStyle,
            fontStyle: _draftFontStyle,
            sizeScale: _draftSizeScale,
            enableAcrylicBlur: _draftEnableAcrylicBlur,
            enableDesktopEffects: _draftEnableDesktopEffects,
            enableCelebrationSound: _draftEnableCelebrationSound,
            celebrationVolume: _draftCelebrationVolume,
            win11WidgetOnly: _draftWin11WidgetOnly,
            snapEdges: _draftSnapEdges,
            startWithWindows: _draftStartup,
            weatherCity: cityInput,
            backgroundMode: _draftBgMode,
            fixedBackgroundIndex: _draftFixedBgIndex,
            backgroundOpacity: _draftBgOpacity,
            alertPosition: _draftAlertPosition,
            reminderViewFilter: _draftReminderViewFilter,
            customRemindersFolder: _draftCustomRemindersFolder,
            autoOpenGoogleCalendarOnAdd: _draftAutoOpenGoogleCalendar,
            showDailyProverb: _draftShowDailyProverb,
            doNotDisturbMode: _draftDoNotDisturbMode);

        _isCommitted = true;
        Close();
    }

    private void ResetPosition_Click(object sender, RoutedEventArgs e)
    {
        _host.ResetPositionFromSettings();
        PositionBesideHost();
    }

    private void CreateShortcut_Click(object sender, RoutedEventArgs e)
    {
        var (success, message) = ShortcutService.CreateDesktopShortcut();
        System.Windows.MessageBox.Show(
            this,
            message,
            "Tạo Shortcut Desktop",
            MessageBoxButton.OK,
            success ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private void AutoUpdateCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        _host.SetAutoCheckUpdates(AutoUpdateCheck.IsChecked == true);
    }

    private async void CheckUpdateNow_Click(object sender, RoutedEventArgs e)
    {
        CheckUpdateBtn.IsEnabled = false;
        CheckUpdateBtnText.Text = "Đang kiểm tra...";
        UpdateCheckStatusText.Text = "Đang kết nối GitHub Releases...";
        UpdateCheckStatusText.Visibility = Visibility.Visible;

        var (_, hasUpdate, msg) = await _host.CheckForUpdatesAsync(manualTrigger: true);
        CheckUpdateBtn.IsEnabled = true;
        CheckUpdateBtnText.Text = "Cập nhật";
        UpdateCheckStatusText.Text = msg;
        if (hasUpdate) UpdateCheckStatusText.Visibility = Visibility.Collapsed;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
