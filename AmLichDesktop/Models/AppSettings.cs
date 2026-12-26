namespace AmLichDesktop.Models;

public enum WidgetLayerMode
{
    DesktopBottom,
    Normal,
    AlwaysOnTop
}

public enum WidgetTheme
{
    VanNienGreen,
    DarkGlass,
    LightPaper,
    TraditionalRed,
    JadeNight,
    LacquerGold,
    MistySky
}

public enum WidgetDisplayMode
{
    /// <summary>Đầy đủ: Dương/Âm lịch, Đồng hồ, Thời tiết, Mệnh ngày &amp; Giờ hoàng đạo, Lịch tháng &amp; Nhắc việc</summary>
    FullCalendar,

    /// <summary>Gọn: Dương/Âm lịch, Đồng hồ ngày giờ &amp; Nhắc việc</summary>
    ClockAndReminders,

    /// <summary>Thời tiết: Dương/Âm lịch, Đồng hồ, Thời tiết &amp; Nhắc việc</summary>
    ClockRemindersAndWeather,

    /// <summary>Hoàng đạo: Dương/Âm lịch, Mệnh ngày, Giờ hoàng đạo, Tuổi xung &amp; Nhắc việc</summary>
    AuspiciousInfo
}

public enum WidgetBackgroundMode
{
    /// <summary>Không dùng ảnh nền (nền màu chủ đề)</summary>
    None,

    /// <summary>Tự động thay đổi ngẫu nhiên từ 30 tấm nền Việt Nam</summary>
    Random,

    /// <summary>Cố định 1 tấm nền Việt Nam (1..30)</summary>
    Fixed
}

public enum ReminderAlertPosition
{
    /// <summary>Hiển thị giữa màn hình, nổi trên mọi ứng dụng</summary>
    CenterScreen,

    /// <summary>Hiển thị dưới góc đồng hồ (góc phải dưới), nổi trên mọi ứng dụng</summary>
    BottomRightCorner
}

public enum ReminderViewFilter
{
    /// <summary>Chỉ hiển thị nhắc việc của ngày đang chọn</summary>
    ByDay,

    /// <summary>Hiển thị tất cả nhắc việc trong tuần (T2 – CN)</summary>
    ByWeek,

    /// <summary>Hiển thị toàn bộ danh sách nhắc việc</summary>
    All
}

public enum WidgetFrameStyle
{
    /// <summary>Hiện đại: Bo tròn mềm, viền mảnh ánh kính</summary>
    ModernGlass,

    /// <summary>Không viền: Tối giản, ẩn khung viền ngoài &amp; khung thẻ con</summary>
    Borderless,

    /// <summary>Cổ điển Việt Nam: Viền kép + 4 góc hoa văn hồi văn truyền thống</summary>
    ClassicDouble,

    /// <summary>Ánh kim: Viền vàng kim loại có ánh sáng dịu</summary>
    GoldGlow,

    /// <summary>Vuông sắc nét: Góc bo nhỏ gọn gàng kiểu lịch để bàn</summary>
    SharpMinimal,

    /// <summary>Chữ Thọ (Hoành phi): Viền kép dày + hồi văn bậc thang + huy hiệu chữ Thọ</summary>
    ClassicLongevity,

    /// <summary>Hoa Sen (Liên hoa): Viền kép bo mềm + cánh hoa sen nở 4 góc</summary>
    ClassicLotus,

    /// <summary>Trống Đồng (Đông Sơn): Vòng tròn đồng tâm 4 góc + họa tiết mặt trời Lạc Việt</summary>
    ClassicDongSon,

    /// <summary>Trúc Lâm (Thủy mặc): Khung đốt trúc + nhánh lá trúc mềm mại 4 góc</summary>
    ClassicBamboo,

    /// <summary>Cung Đình (Huế): Khung góc vát cổ kính + hoa văn vân khánh cung đình</summary>
    ClassicImperial,

    /// <summary>Mây Trời (Tường vân): Viền kép mềm cùng dải mây lành uốn lượn 4 góc</summary>
    ClassicCloud,

    /// <summary>Kim Tiền (Tài lộc): Họa tiết đồng tiền cổ gắn 4 góc và tâm cạnh ánh kim</summary>
    ClassicCoin,

    /// <summary>Hoa Mai (Ngày Tết): Nhành hoa mai 5 cánh và nụ xuân nở ở 4 góc</summary>
    ClassicApricot,

    /// <summary>Cuốn Thư (Thư pháp): Khung cuốn thư cuộn tròn cổ điển ở 4 góc</summary>
    ClassicScroll,

    /// <summary>Sơn Mài (Khảm trai): Khung ánh kim kết hợp hoa văn hình thoi khảm trai tinh xảo</summary>
    ClassicLacquered
}

public enum WidgetFontStyle
{
    /// <summary>Hiện đại (Segoe UI)</summary>
    Modern,

    /// <summary>Cổ điển có chân (Cambria / Georgia)</summary>
    ClassicSerif,

    /// <summary>Thanh mảnh hiện đại (Bahnschrift / Segoe UI Light)</summary>
    SleekLight
}

public enum WidgetSizeScale
{
    /// <summary>Nhỏ (88%)</summary>
    Small,

    /// <summary>Vừa (100%)</summary>
    Medium,

    /// <summary>Lớn (112%)</summary>
    Large
}

public enum WidgetShapeStyle
{
    /// <summary>Chữ nhật đứng truyền thống (Lịch bloc chuẩn)</summary>
    Rectangle,

    /// <summary>Mái Vòm (Vòm Đình): Đỉnh bo vòm tròn mềm mại sang trọng</summary>
    ArchDome,

    /// <summary>Bát Giác (Góc vát cổ điển): Khung 8 cạnh vát góc tinh xảo</summary>
    OctagonChamfer,

    /// <summary>Ngang (Màn hình rộng): Bố cục 2 cột nằm ngang nhỏ gọn</summary>
    HorizontalWide,

    /// <summary>Tròn (Huy chương / Mặt trống): Đồng hồ &amp; lịch Âm Dương hình tròn độc đáo</summary>
    CircularMedallion,

    /// <summary>Lịch Xé Bloc Truyền Thống: Gáy đỏ đinh vàng, câu ca dao mỗi ngày &amp; hiệu ứng lật tờ</summary>
    TearOffBloc,

    /// <summary>Cuốn Thư Dọc: Trục tranh thư pháp mảnh gọn sát mép màn hình</summary>
    VerticalScroll,

    /// <summary>Tuần Trăng Âm Lịch: Mô phỏng pha Mặt Trăng thiên văn thực tế theo ngày Âm</summary>
    MoonPhase
}

public sealed class AppSettings
{
    public double? Left { get; set; }
    public double? Top { get; set; }
    public double Opacity { get; set; } = 0.94;
    public double TextOpacity { get; set; } = 1.0;
    public WidgetFrameStyle FrameStyle { get; set; } = WidgetFrameStyle.ModernGlass;
    public WidgetShapeStyle ShapeStyle { get; set; } = WidgetShapeStyle.Rectangle;
    public WidgetFontStyle FontStyle { get; set; } = WidgetFontStyle.Modern;
    public WidgetSizeScale SizeScale { get; set; } = WidgetSizeScale.Medium;
    public bool EnableAcrylicBlur { get; set; } = false;
    public bool EnableDesktopCelebrationEffects { get; set; } = true;
    public bool EnableCelebrationSound { get; set; } = true;
    public double CelebrationVolume { get; set; } = 0.65;
    public bool DoNotDisturbMode { get; set; } = false;
    public bool IsPositionLocked { get; set; } = false;
    public bool ShowDailyProverb { get; set; } = true;
    public bool Win11WidgetOnlyMode { get; set; } = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);
    public WidgetDisplayMode DisplayMode { get; set; } = WidgetDisplayMode.FullCalendar;
    public bool IsBlocMonthExpanded { get; set; } = true;
    public bool IsRemindersCollapsed { get; set; } = false;
    public ReminderViewFilter ReminderViewFilter { get; set; } = ReminderViewFilter.ByDay;
    public ReminderAlertPosition ReminderAlertPosition { get; set; } = ReminderAlertPosition.CenterScreen;
    public bool SnapToScreenEdges { get; set; } = true;
    public bool StartWithWindows { get; set; } = false;
    public bool AutoCheckUpdates { get; set; } = true;
    public string? SkippedUpdateVersion { get; set; }
    public WidgetLayerMode LayerMode { get; set; } = WidgetLayerMode.DesktopBottom;
    public WidgetTheme Theme { get; set; } = WidgetTheme.DarkGlass;

    // 30 Vietnamese heritage backgrounds
    public WidgetBackgroundMode BackgroundMode { get; set; } = WidgetBackgroundMode.Random;
    public int FixedBackgroundIndex { get; set; } = 1;
    public double BackgroundOpacity { get; set; } = 0.45;

    // Zero-Client-ID Sync settings: optional custom folder (e.g. Google Drive / OneDrive) for reminders.json
    public string CustomRemindersFolder { get; set; } = string.Empty;
    public bool AutoOpenGoogleCalendarOnAdd { get; set; } = false;

    // Weather settings (empty or "Tự động" uses IP geolocation with fallback to Hà Nội)
    public string WeatherCity { get; set; } = string.Empty;
    public double? WeatherLatitude { get; set; }
    public double? WeatherLongitude { get; set; }
    public string? WeatherResolvedLocation { get; set; }
}
