using AmLichDesktop.Services;

int passed = 0;
int failed = 0;

void AssertEqual<T>(string name, T expected, T actual)
{
    if (EqualityComparer<T>.Default.Equals(expected, actual))
    {
        passed++;
        Console.WriteLine($"[PASS] {name}: {actual}");
    }
    else
    {
        failed++;
        Console.WriteLine($"[FAIL] {name}: expected '{expected}', got '{actual}'");
    }
}

void AssertLunar(string name, int sDay, int sMonth, int sYear, int lDay, int lMonth, int lYear, bool isLeap, string expectedYearCanChi)
{
    var solar = new DateTime(sYear, sMonth, sDay);
    var lunar = LunarCalendarEngine.GetLunarDate(solar);
    bool match = lunar.Day == lDay && lunar.Month == lMonth && lunar.Year == lYear &&
                 lunar.IsLeapMonth == isLeap && lunar.YearCanChi == expectedYearCanChi;
    if (match)
    {
        passed++;
        Console.WriteLine($"[PASS] {name}: DL {solar:dd/MM/yyyy} -> AL {lunar.Day}/{lunar.Month}{(lunar.IsLeapMonth ? "N" : "")}/{lunar.Year} ({lunar.YearCanChi})");
    }
    else
    {
        failed++;
        Console.WriteLine($"[FAIL] {name}: DL {solar:dd/MM/yyyy} expected {lDay}/{lMonth}{(isLeap ? "N" : "")}/{lYear} ({expectedYearCanChi}), got {lunar.Day}/{lunar.Month}{(lunar.IsLeapMonth ? "N" : "")}/{lunar.Year} ({lunar.YearCanChi})");
    }
}

// 1. Known Vietnamese Lunar New Year (Tet Nguyen Dan) dates (GMT+7)
AssertLunar("Tết Giáp Thìn 2024", 10, 2, 2024, 1, 1, 2024, false, "Giáp Thìn");
AssertLunar("Tết Ất Tỵ 2025", 29, 1, 2025, 1, 1, 2025, false, "Ất Tỵ");
AssertLunar("Tết Bính Ngọ 2026", 17, 2, 2026, 1, 1, 2026, false, "Bính Ngọ");
AssertLunar("Tết Đinh Mùi 2027", 6, 2, 2027, 1, 1, 2027, false, "Đinh Mùi");
AssertLunar("Tết Mậu Thân 2028", 26, 1, 2028, 1, 1, 2028, false, "Mậu Thân");

// 2. Known Vietnamese Leap Months
AssertLunar("Tháng 2 nhuận Quý Mão 2023", 22, 3, 2023, 1, 2, 2023, true, "Quý Mão");
AssertLunar("Tháng 6 nhuận Ất Tỵ 2025", 25, 7, 2025, 1, 6, 2025, true, "Ất Tỵ");

// 3. Known Vietnamese Holidays in 2026 (including newly added holidays)
var gioTo2026 = LunarCalendarEngine.GetLunarDate(new DateTime(2026, 4, 26));
AssertEqual("Giỗ Tổ Hùng Vương 2026 (26/04/2026)", "Giỗ Tổ Hùng Vương (Nghỉ lễ)", gioTo2026.HolidayName);

var trungThu2026 = LunarCalendarEngine.GetLunarDate(new DateTime(2026, 9, 25));
AssertEqual("Tết Trung Thu 2026 (25/09/2026)", "Tết Trung Thu", trungThu2026.HolidayName);

var giaoThua2026 = LunarCalendarEngine.GetLunarDate(new DateTime(2026, 2, 16));
AssertEqual("Đêm Giao Thừa 2026 (16/02/2026)", "Đêm Giao Thừa (Tất Niên)", giaoThua2026.HolidayName);

var thuongBinh2026 = LunarCalendarEngine.GetLunarDate(new DateTime(2026, 7, 27));
AssertEqual("Ngày Thương binh – Liệt sĩ (27/07/2026)", "Ngày Thương binh – Liệt sĩ", thuongBinh2026.HolidayName);

var vanHoaVn2026 = LunarCalendarEngine.GetLunarDate(new DateTime(2026, 11, 24));
AssertEqual("Ngày Văn hóa Việt Nam (24/11/2026)", "Ngày Văn hóa Việt Nam (Nghỉ lễ)", vanHoaVn2026.HolidayName);

var quocKhanh2026 = LunarCalendarEngine.GetLunarDate(new DateTime(2026, 9, 2));
AssertEqual("Ngày Quốc khánh (02/09/2026)", "Quốc khánh Việt Nam (Nghỉ lễ)", quocKhanh2026.HolidayName);

var tet2027 = LunarCalendarEngine.GetLunarDate(new DateTime(2027, 2, 6));
var tet2027Fest = HolidayService.GetLunarFestivalInfo(tet2027);
AssertEqual("Tết Nguyên Đán Mùng 1 2027 tier", LunarFestivalTier.TetNguyenDan, tet2027Fest?.Tier ?? LunarFestivalTier.None);

var giaoThua2027 = LunarCalendarEngine.GetLunarDate(new DateTime(2027, 2, 5));
var giaoThua2027Fest = HolidayService.GetLunarFestivalInfo(giaoThua2027);
AssertEqual("Đêm Giao Thừa 29 Chạp 2027 tier", LunarFestivalTier.TetNguyenDan, giaoThua2027Fest?.Tier ?? LunarFestivalTier.None);

var trungThuFest = HolidayService.GetLunarFestivalInfo(trungThu2026);
AssertEqual("Tết Trung Thu 2026 festival tier", LunarFestivalTier.TraditionalTet, trungThuFest?.Tier ?? LunarFestivalTier.None);

var vanHoaFest = HolidayService.GetFestivalInfo(new DateTime(2026, 11, 24), vanHoaVn2026);
AssertEqual("Ngày Văn hóa Việt Nam (24/11) tier", LunarFestivalTier.NationalHoliday, vanHoaFest?.Tier ?? LunarFestivalTier.None);

var quocKhanhFest = HolidayService.GetFestivalInfo(new DateTime(2026, 9, 2), quocKhanh2026);
AssertEqual("Quốc khánh (02/09) tier", LunarFestivalTier.NationalHoliday, quocKhanhFest?.Tier ?? LunarFestivalTier.None);

var thuongBinhFest = HolidayService.GetFestivalInfo(new DateTime(2026, 7, 27), thuongBinh2026);
AssertEqual("Ngày Thương binh – Liệt sĩ (27/07) tier", LunarFestivalTier.VietnamObservance, thuongBinhFest?.Tier ?? LunarFestivalTier.None);

var qdnd2026 = LunarCalendarEngine.GetLunarDate(new DateTime(2026, 12, 22));
var qdndFest = HolidayService.GetFestivalInfo(new DateTime(2026, 12, 22), qdnd2026);
AssertEqual("Ngày QĐND Việt Nam (22/12) mood", FestivalMood.NationalPride, qdndFest?.Mood ?? default);
AssertEqual("Ngày Thương binh – Liệt sĩ (27/07) mood", FestivalMood.SolemnGratitude, thuongBinhFest?.Mood ?? default);
AssertEqual("Ngày Văn hóa Việt Nam (24/11) mood", FestivalMood.CulturalHeritage, vanHoaFest?.Mood ?? default);
AssertEqual("Tết Trung Thu mood", FestivalMood.MoonlightLantern, trungThuFest?.Mood ?? default);
var pnvn2026 = LunarCalendarEngine.GetLunarDate(new DateTime(2026, 10, 20));
AssertEqual("Ngày Phụ nữ VN (20/10) mood", FestivalMood.WarmCelebration, HolidayService.GetFestivalInfo(new DateTime(2026, 10, 20), pnvn2026)?.Mood ?? default);
var noel2026 = LunarCalendarEngine.GetLunarDate(new DateTime(2026, 12, 25));
AssertEqual("Lễ Giáng sinh (25/12) mood", FestivalMood.WinterChristmas, HolidayService.GetFestivalInfo(new DateTime(2026, 12, 25), noel2026)?.Mood ?? default);

// Full-screen desktop celebration detection tests (Tết, 30/4, Rằm Trung Thu)
AssertEqual("Desktop celebration Mùng 1 Tết 2027", AmLichDesktop.DesktopCelebrationMode.TetFireworks, AmLichDesktop.DesktopCelebrationOverlay.DetectCelebrationMode(new DateTime(2027, 2, 6), LunarCalendarEngine.GetLunarDate(new DateTime(2027, 2, 6))));
AssertEqual("Desktop celebration 30/4", AmLichDesktop.DesktopCelebrationMode.Reunification30AprilFireworks, AmLichDesktop.DesktopCelebrationOverlay.DetectCelebrationMode(new DateTime(2026, 4, 30), LunarCalendarEngine.GetLunarDate(new DateTime(2026, 4, 30))));
AssertEqual("Desktop celebration Rằm Trung Thu 2026", AmLichDesktop.DesktopCelebrationMode.MidAutumnMoonLanterns, AmLichDesktop.DesktopCelebrationOverlay.DetectCelebrationMode(new DateTime(2026, 9, 25), LunarCalendarEngine.GetLunarDate(new DateTime(2026, 9, 25))));
AssertEqual("Desktop celebration ordinary day", AmLichDesktop.DesktopCelebrationMode.None, AmLichDesktop.DesktopCelebrationOverlay.DetectCelebrationMode(new DateTime(2026, 12, 23), LunarCalendarEngine.GetLunarDate(new DateTime(2026, 12, 23))));

// 4. Current Date Check (19/12/2026) matching Lịch Vạn Niên screenshot
var sampleDay = LunarCalendarEngine.GetLunarDate(new DateTime(2026, 12, 19));
Console.WriteLine($"[INFO] 19/12/2026 -> {sampleDay.FullDisplay} | Ngày {sampleDay.DayCanChi} | Tháng {sampleDay.MonthCanChi} | Mệnh {sampleDay.DayElement} | {sampleDay.QualityDisplay}");
Console.WriteLine($"[INFO] Giờ Hoàng Đạo: {sampleDay.AuspiciousHours}");
Console.WriteLine($"[INFO] Tuổi xung: {sampleDay.ClashingAges}");
AssertEqual("19/12/2026 Mệnh ngày (Đinh Mão)", "Lư trung hỏa", sampleDay.DayElement);
AssertEqual("19/12/2026 Tuổi xung (Đinh Mão)", "Ất Dậu, Quý Dậu, Quý Tỵ, Quý Hợi", sampleDay.ClashingAges);
AssertEqual("19/12/2026 Sự kiện", "Ngày Toàn quốc kháng chiến", sampleDay.HolidayName);

// 5. Full 11-year round-trip Solar -> Lunar -> Solar test (2020..2030)
int roundTripDays = 0;
int roundTripErrors = 0;
for (var dt = new DateTime(2020, 1, 1); dt <= new DateTime(2030, 12, 31); dt = dt.AddDays(1))
{
    roundTripDays++;
    var (ld, lm, ly, leap) = LunarCalendarEngine.ConvertSolar2Lunar(dt.Day, dt.Month, dt.Year);
    var back = LunarCalendarEngine.ConvertLunar2Solar(ld, lm, ly, leap);
    if (back != dt)
    {
        roundTripErrors++;
        Console.WriteLine($"[FAIL] Round-trip mismatch: {dt:yyyy-MM-dd} -> {ld}/{lm}{(leap ? "N" : "")}/{ly} -> {back:yyyy-MM-dd}");
    }
}
AssertEqual($"Round-trip Solar<->Lunar ({roundTripDays} days: 2020-2030)", 0, roundTripErrors);

// 6. ReminderService unit tests (Solar, Lunar, Monthly, Yearly, Persistence, Due Notifications)
string tempRemindersPath = Path.Combine(Path.GetTempPath(), $"amlich_test_reminders_{Guid.NewGuid():N}.json");
try
{
    var remSvc = new ReminderService(tempRemindersPath);

    // One-time Solar reminder
    remSvc.Add(new AmLichDesktop.Models.ReminderItem
    {
        Title = "Họp cuối năm",
        CalendarType = AmLichDesktop.Models.ReminderCalendarType.Solar,
        Recurrence = AmLichDesktop.Models.ReminderRecurrence.None,
        Year = 2026,
        Month = 12,
        Day = 19,
        RemindTime = "09:30"
    });

    // Monthly Lunar reminder (every 15th = Rằm)
    remSvc.Add(new AmLichDesktop.Models.ReminderItem
    {
        Title = "Cúng Rằm hằng tháng",
        CalendarType = AmLichDesktop.Models.ReminderCalendarType.Lunar,
        Recurrence = AmLichDesktop.Models.ReminderRecurrence.Monthly,
        Year = 2026,
        Month = 11,
        Day = 15,
        RemindTime = "07:00"
    });

    // Yearly Lunar reminder (Giỗ Tổ / Memorial day on 10/3 Lunar)
    remSvc.Add(new AmLichDesktop.Models.ReminderItem
    {
        Title = "Ngày giỗ gia đình",
        CalendarType = AmLichDesktop.Models.ReminderCalendarType.Lunar,
        Recurrence = AmLichDesktop.Models.ReminderRecurrence.Yearly,
        Year = 2026,
        Month = 3,
        Day = 10
    });

    // Reload from disk to verify persistence
    var reloadedSvc = new ReminderService(tempRemindersPath);
    AssertEqual("Reminder persistence count", 3, reloadedSvc.AllReminders.Count);

    var d19Dec = new DateTime(2026, 12, 19);
    AssertEqual("Solar one-time reminder match (19/12/2026)", 1, reloadedSvc.GetRemindersForDate(d19Dec, LunarCalendarEngine.GetLunarDate(d19Dec)).Count);

    // Trung Thu 25/09/2026 is 15/8 Lunar -> should match Monthly Lunar 15th reminder!
    var dTrungThu = new DateTime(2026, 9, 25);
    AssertEqual("Lunar monthly Rằm reminder match (25/09/2026 = 15/8 ÂL)", 1, reloadedSvc.GetRemindersForDate(dTrungThu, LunarCalendarEngine.GetLunarDate(dTrungThu)).Count);

    // 10/3 Lunar in 2027 (16/04/2027 Solar) -> should match Yearly Lunar 10/3 reminder!
    var dGio2027 = LunarCalendarEngine.ConvertLunar2Solar(10, 3, 2027, false);
    AssertEqual("Lunar yearly reminder match in next year (10/3/2027 ÂL)", 1, reloadedSvc.GetRemindersForDate(dGio2027, LunarCalendarEngine.GetLunarDate(dGio2027)).Count);

    // Due notification time check
    var dueBefore = reloadedSvc.GetDueNotifications(new DateTime(2026, 12, 19, 9, 0, 0), LunarCalendarEngine.GetLunarDate(d19Dec));
    AssertEqual("Due notifications before 09:30", 0, dueBefore.Count);
    var dueAfter = reloadedSvc.GetDueNotifications(new DateTime(2026, 12, 19, 9, 35, 0), LunarCalendarEngine.GetLunarDate(d19Dec));
    AssertEqual("Due notifications after 09:30", 1, dueAfter.Count);

    // Creation suppression & flexible time parsing checks (never fire immediately for past/all-day created today, DO fire for future time)
    var nowTest = new DateTime(2026, 12, 19, 15, 30, 10);
    var lunarTest = LunarCalendarEngine.GetLunarDate(nowTest.Date);
    var remFutureToday = new AmLichDesktop.Models.ReminderItem { CalendarType = AmLichDesktop.Models.ReminderCalendarType.Solar, Year = 2026, Month = 12, Day = 19, RemindTime = "16:00" };
    var remPastToday = new AmLichDesktop.Models.ReminderItem { CalendarType = AmLichDesktop.Models.ReminderCalendarType.Solar, Year = 2026, Month = 12, Day = 19, RemindTime = "08:00" };
    var remAllDayToday = new AmLichDesktop.Models.ReminderItem { CalendarType = AmLichDesktop.Models.ReminderCalendarType.Solar, Year = 2026, Month = 12, Day = 19, RemindTime = null };
    var remTomorrow = new AmLichDesktop.Models.ReminderItem { CalendarType = AmLichDesktop.Models.ReminderCalendarType.Solar, Year = 2026, Month = 12, Day = 20, RemindTime = null };
    AssertEqual("Suppress immediate alert for future time today (16:00 > 15:30)", false, ReminderService.ShouldSuppressImmediateAlertOnCreate(remFutureToday, nowTest, lunarTest));
    AssertEqual("Suppress immediate alert for past time today (08:00 <= 15:30)", true, ReminderService.ShouldSuppressImmediateAlertOnCreate(remPastToday, nowTest, lunarTest));
    AssertEqual("Suppress immediate alert for all-day created today after 07:00", true, ReminderService.ShouldSuppressImmediateAlertOnCreate(remAllDayToday, nowTest, lunarTest));
    AssertEqual("Suppress immediate alert for tomorrow all-day reminder", false, ReminderService.ShouldSuppressImmediateAlertOnCreate(remTomorrow, nowTest, lunarTest));
    AssertEqual("TryParseTime parses 16h30", true, ReminderService.TryParseTime("16h30", out var t1630) && t1630 == new TimeSpan(16, 30, 0));
    AssertEqual("TryParseTime parses 16h", true, ReminderService.TryParseTime("16h", out var t1600) && t1600 == new TimeSpan(16, 0, 0));

    // ReminderViewFilter (ByDay, ByWeek, All) & portable storage path check
    var byDay = reloadedSvc.GetDisplayReminders(AmLichDesktop.Models.ReminderViewFilter.ByDay, d19Dec, LunarCalendarEngine.GetLunarDate(d19Dec));
    var byWeek = reloadedSvc.GetDisplayReminders(AmLichDesktop.Models.ReminderViewFilter.ByWeek, d19Dec, LunarCalendarEngine.GetLunarDate(d19Dec));
    var allItems = reloadedSvc.GetDisplayReminders(AmLichDesktop.Models.ReminderViewFilter.All, d19Dec, LunarCalendarEngine.GetLunarDate(d19Dec));
    AssertEqual("Reminder filter ByDay count", 1, byDay.Count);
    AssertEqual("Reminder filter ByWeek count (19/12 in Mon-Sun week)", 1, byWeek.Count);
    AssertEqual("Reminder filter All count", 3, allItems.Count);
    string portablePath = ReminderService.GetPortableStoragePath();
    AssertEqual("Portable reminders.json located in app folder", true,
        portablePath.EndsWith("reminders.json", StringComparison.OrdinalIgnoreCase) &&
        Path.GetDirectoryName(portablePath) == Path.GetDirectoryName(Environment.ProcessPath));

    // Two-way cloud sync merge test (new cloud item + newer tombstone delete)
    var existingFirst = reloadedSvc.AllReminders[0];
    var cloudBatch = new List<AmLichDesktop.Models.ReminderItem>
    {
        new()
        {
            Id = "cloud_item_999",
            Title = "Nhắc từ máy khác trên Google Drive",
            CalendarType = AmLichDesktop.Models.ReminderCalendarType.Solar,
            Year = 2026, Month = 12, Day = 25,
            UpdatedAtUtc = DateTime.UtcNow.AddMinutes(5)
        },
        new()
        {
            Id = existingFirst.Id,
            Title = existingFirst.Title,
            CalendarType = existingFirst.CalendarType,
            Year = existingFirst.Year, Month = existingFirst.Month, Day = existingFirst.Day,
            IsDeleted = true,
            UpdatedAtUtc = DateTime.UtcNow.AddMinutes(10)
        }
    };
    bool merged = reloadedSvc.MergeFromCloud(cloudBatch);
    AssertEqual("Cloud MergeFromCloud applied changes", true, merged);
    AssertEqual("Cloud MergeFromCloud active count (3 - 1 deleted + 1 added = 3)", 3, reloadedSvc.AllReminders.Count);
    AssertEqual("Cloud added item present", true, reloadedSvc.AllReminders.Any(r => r.Id == "cloud_item_999"));
    AssertEqual("Cloud tombstone deleted item hidden", false, reloadedSvc.AllReminders.Any(r => r.Id == existingFirst.Id));

    // Zero-Client-ID Google Calendar template URL check
    string gcalUrl = CloudSyncHelper.BuildGoogleCalendarEventUrl(reloadedSvc.AllReminders.First(r => r.Id == "cloud_item_999"));
    AssertEqual("Google Calendar URL starts with template endpoint", true,
        gcalUrl.StartsWith("https://calendar.google.com/calendar/render?action=TEMPLATE", StringComparison.Ordinal));

    // Inline ReminderService.Update check
    bool updated = reloadedSvc.Update(
        "cloud_item_999",
        "Nhắc đã chỉnh sửa nội dung",
        AmLichDesktop.Models.ReminderCalendarType.Solar,
        AmLichDesktop.Models.ReminderRecurrence.Monthly,
        2026, 12, 25, false, "16:45", null);
    var editedRem = reloadedSvc.AllReminders.First(r => r.Id == "cloud_item_999");
    AssertEqual("ReminderService.Update succeeded", true, updated);
    AssertEqual("ReminderService.Update title & time applied", "Nhắc đã chỉnh sửa nội dung|16:45", $"{editedRem.Title}|{editedRem.RemindTime}");
}
finally
{
    if (File.Exists(tempRemindersPath)) File.Delete(tempRemindersPath);
}

// 7. WeatherService WMO code mapping & live Open-Meteo check
var (clearDesc, clearIcon) = WeatherService.MapWeatherCode(0, isDay: true);
AssertEqual("Weather code 0 (day)", "Trời quang", clearDesc);
var (rainDesc, _) = WeatherService.MapWeatherCode(63, isDay: true);
AssertEqual("Weather code 63 (rain)", "Mưa vừa", rainDesc);
var (stormDesc, _) = WeatherService.MapWeatherCode(95, isDay: false);
AssertEqual("Weather code 95 (storm)", "Mưa dông", stormDesc);

try
{
    // Test genuine automatic Windows Location detection (NO hardcoded city!)
    var autoDetected = await WeatherService.DetectCurrentLocationAsync();
    AssertEqual("Auto DetectCurrentLocationAsync returned location", true, autoDetected.HasValue);
    if (autoDetected.HasValue)
    {
        Console.WriteLine($"[PASS] Auto-detected current location: {autoDetected.Value.LocationName} ({autoDetected.Value.Lat:0.0000}, {autoDetected.Value.Lon:0.0000}, isFallbackIp={autoDetected.Value.IsApproximateIp})");
        var liveWeather = await WeatherService.FetchWeatherAsync(autoDetected.Value.Lat, autoDetected.Value.Lon, autoDetected.Value.LocationName);
        Console.WriteLine($"[PASS] Live Auto Weather ({liveWeather.LocationName}): {liveWeather.TemperatureDisplay} · {liveWeather.Description} · {liveWeather.DetailsDisplay}");
        passed++;
    }
}
catch (Exception ex)
{
    Console.WriteLine($"[WARN] Live weather fetch skipped/offline: {ex.Message}");
}

// 8. Windows 10/11 Desktop Shell & Win+D detection check
IntPtr desktopShellHwnd = Win32Helper.GetDesktopShellOwnerHandle();
Console.WriteLine($"[INFO] OS Windows 11 detected: {Win32Helper.IsWindows11} (Build {Win32Helper.WindowsBuildNumber}), DesktopShellOwner=0x{desktopShellHwnd.ToInt64():X}");
AssertEqual("Windows desktop shell handle available", true, desktopShellHwnd != IntPtr.Zero);
AssertEqual("IsDesktopShellWindow identifies desktop host", true, Win32Helper.IsDesktopShellWindow(desktopShellHwnd));

// 9. 30 Vietnamese heritage backgrounds catalog check
AssertEqual("Vietnamese backgrounds catalog count", 30, BackgroundService.AllBackgrounds.Count);
int rnd1 = BackgroundService.PickRandomIndex(1);
AssertEqual("Random background excludes current index", true, rnd1 != 1 && rnd1 >= 1 && rnd1 <= 30);

// 10. Full-screen celebration detection & culturally time-appropriate scheduling check
var xmasEve = new DateTime(2026, 12, 24, 20, 0, 0);
var xmasEveLunar = LunarCalendarEngine.GetLunarDate(xmasEve.Date);
AssertEqual("DetectCelebrationMode 24/12 -> ChristmasSnowfall", AmLichDesktop.DesktopCelebrationMode.ChristmasSnowfall, AmLichDesktop.DesktopCelebrationOverlay.DetectCelebrationMode(xmasEve.Date, xmasEveLunar));
AssertEqual("Christmas Eve at 10:00 suppressed", (string?)null, AmLichDesktop.DesktopCelebrationOverlay.GetAutoCelebrationSlotKey(new DateTime(2026, 12, 24, 10, 0, 0), xmasEveLunar, out _));
AssertEqual("Christmas Eve at 20:00 triggers", "2026-12-24-xmas-eve", AmLichDesktop.DesktopCelebrationOverlay.GetAutoCelebrationSlotKey(xmasEve, xmasEveLunar, out var xmasMode));
AssertEqual("Christmas Eve out mode", AmLichDesktop.DesktopCelebrationMode.ChristmasSnowfall, xmasMode);

var midAutumnDay = new DateTime(2026, 9, 25); // 15/8 ÂL 2026
var midAutumnLunar = LunarCalendarEngine.GetLunarDate(midAutumnDay);
AssertEqual("Mid-Autumn at 14:00 suppressed (daytime)", (string?)null, AmLichDesktop.DesktopCelebrationOverlay.GetAutoCelebrationSlotKey(new DateTime(2026, 9, 25, 14, 0, 0), midAutumnLunar, out _));
AssertEqual("Mid-Autumn at 19:30 triggers (evening)", "2026-09-25-midautumn-night", AmLichDesktop.DesktopCelebrationOverlay.GetAutoCelebrationSlotKey(new DateTime(2026, 9, 25, 19, 30, 0), midAutumnLunar, out _));

var apr30 = new DateTime(2026, 4, 30);
var apr30Lunar = LunarCalendarEngine.GetLunarDate(apr30);
AssertEqual("30/4 at 14:00 suppressed", (string?)null, AmLichDesktop.DesktopCelebrationOverlay.GetAutoCelebrationSlotKey(new DateTime(2026, 4, 30, 14, 0, 0), apr30Lunar, out _));
AssertEqual("30/4 at 20:15 triggers evening fireworks", "2026-04-30-nat-fireworks", AmLichDesktop.DesktopCelebrationOverlay.GetAutoCelebrationSlotKey(new DateTime(2026, 4, 30, 20, 15, 0), apr30Lunar, out _));

// 11. Real holiday audio assets check across all 4 modes
string audioAssetsDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "AmLichDesktop", "Assets", "Audio"));
foreach (var audioMode in new[]
{
    AmLichDesktop.DesktopCelebrationMode.TetFireworks,
    AmLichDesktop.DesktopCelebrationMode.Reunification30AprilFireworks,
    AmLichDesktop.DesktopCelebrationMode.MidAutumnMoonLanterns,
    AmLichDesktop.DesktopCelebrationMode.ChristmasSnowfall
})
{
    string? fileName = CelebrationAudioService.GetAssetFileName(audioMode);
    string fullPath = fileName is not null ? Path.Combine(audioAssetsDir, fileName) : string.Empty;
    bool existsAndValid = !string.IsNullOrEmpty(fullPath) && File.Exists(fullPath) && new FileInfo(fullPath).Length > 100_000;
    AssertEqual($"Real audio asset valid for {audioMode} ({fileName})", true, existsAndValid);
}

// 12. Tet & Full-Moon countdown + 1-file Backup/Restore + 0% Opacity preservation + Fullscreen check
var (nextTet, nextTetCanChi, tetDays) = LunarCalendarEngine.GetNextTetCountdown(new DateTime(2026, 12, 22));
AssertEqual("Next Tet from 22/12/2026 is 06/02/2027", new DateTime(2027, 2, 6), nextTet);
AssertEqual("Next Tet CanChi is Đinh Mùi", "Đinh Mùi", nextTetCanChi);
AssertEqual("Days remaining to Tet 2027 from 22/12/2026", 46, tetDays);

var (nextRam, ramMonth, ramDays) = LunarCalendarEngine.GetNextFullMoonCountdown(new DateTime(2026, 12, 22));
AssertEqual("Next Full Moon from 22/12/2026 is 23/12/2026 (15/11 AL)", new DateTime(2026, 12, 23), nextRam);
AssertEqual("Days remaining to Full Moon", 1, ramDays);

string backupPath = Path.Combine(Path.GetTempPath(), $"amlich_backup_test_{Guid.NewGuid():N}.json");
try
{
    var sampleSettings = new AmLichDesktop.Models.AppSettings
    {
        Opacity = 0.0,
        CelebrationVolume = 0.42,
        DisplayMode = AmLichDesktop.Models.WidgetDisplayMode.AuspiciousInfo
    };
    var sampleRems = new List<AmLichDesktop.Models.ReminderItem>
    {
        new() { Title = "Sao lưu mẫu", Year = 2026, Month = 12, Day = 25, RemindTime = "07:00" }
    };
    SettingsService.ExportBackup(backupPath, sampleSettings, sampleRems);
    var restored = SettingsService.ImportBackup(backupPath);
    AssertEqual("Backup import non-null", true, restored is not null);
    AssertEqual("Backup preserves 0% opacity (not clamped to 35%!)", 0.0, restored!.Settings.Opacity);
    AssertEqual("Backup preserves CelebrationVolume", 0.42, restored.Settings.CelebrationVolume);
    AssertEqual("Backup preserves DisplayMode AuspiciousInfo", AmLichDesktop.Models.WidgetDisplayMode.AuspiciousInfo, restored.Settings.DisplayMode);
    AssertEqual("Backup preserves reminder count", 1, restored.Reminders.Count);
}
finally
{
    if (File.Exists(backupPath)) File.Delete(backupPath);
}

_ = Win32Helper.IsOtherAppFullscreen();
Console.WriteLine("[PASS] Win32Helper.IsOtherAppFullscreen executed safely");
passed++;

// 13. End-of-month clamping (Solar 31 in Feb/Apr & Lunar 30 in 29-day short month) + relative countdown badges
var solarMonthly31 = new AmLichDesktop.Models.ReminderItem
{
    Title = "Đóng tiền cuối tháng",
    CalendarType = AmLichDesktop.Models.ReminderCalendarType.Solar,
    Recurrence = AmLichDesktop.Models.ReminderRecurrence.Monthly,
    Year = 2026, Month = 1, Day = 31
};
var feb28 = new DateTime(2026, 2, 28);
var apr30Date = new DateTime(2026, 4, 30);
AssertEqual("Solar monthly day 31 matches Feb 28", true, ReminderService.MatchesDate(solarMonthly31, feb28, LunarCalendarEngine.GetLunarDate(feb28)));
AssertEqual("Solar monthly day 31 matches Apr 30", true, ReminderService.MatchesDate(solarMonthly31, apr30Date, LunarCalendarEngine.GetLunarDate(apr30Date)));

// 16/02/2026 is 29 Chạp (short lunar month of 29 days, tomorrow 17/02/2026 is 1/1 Tết!)
var lunarMonthly30 = new AmLichDesktop.Models.ReminderItem
{
    Title = "Cúng cuối tháng ÂL",
    CalendarType = AmLichDesktop.Models.ReminderCalendarType.Lunar,
    Recurrence = AmLichDesktop.Models.ReminderRecurrence.Monthly,
    Year = 2025, Month = 12, Day = 30
};
var chap29 = new DateTime(2026, 2, 16);
AssertEqual("Lunar monthly day 30 matches 29 Chạp in 29-day month", true, ReminderService.MatchesDate(lunarMonthly30, chap29, LunarCalendarEngine.GetLunarDate(chap29)));
AssertEqual("Relative countdown today", "Hôm nay", ReminderService.FormatRelativeCountdown(feb28, feb28));
AssertEqual("Relative countdown tomorrow", "Ngày mai", ReminderService.FormatRelativeCountdown(feb28.AddDays(1), feb28));
AssertEqual("Relative countdown +4 days", "Còn 4 ngày", ReminderService.FormatRelativeCountdown(feb28.AddDays(4), feb28));

// 14. Windows Startup Registration & StartupApproved Helpers
AssertEqual("ExtractExePath quoted with spaces", @"D:\My Tools\AmLichDesktop.exe",
    SettingsService.ExtractExePathFromRunValue("\"D:\\My Tools\\AmLichDesktop.exe\" --autostart"));
AssertEqual("ExtractExePath unquoted with args", @"C:\Apps\AmLichDesktop.exe",
    SettingsService.ExtractExePathFromRunValue(@"C:\Apps\AmLichDesktop.exe --minimized"));
AssertEqual("StartupApproved 0x02 is enabled", false,
    SettingsService.IsStartupApprovedBytesDisabled([0x02, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]));
AssertEqual("StartupApproved 0x03 is disabled", true,
    SettingsService.IsStartupApprovedBytesDisabled([0x03, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]));
AssertEqual("StartupApproved null is enabled", false,
    SettingsService.IsStartupApprovedBytesDisabled(null));

// 15. Cross-Platform Auto-Updater (SemVer, Asset Selection, Binary Verification)
AssertEqual("Parse v2.5.0 tag", true, UpdateService.TryParseVersionTag("v2.5.0", out var v250));
AssertEqual("Parse v2.10.1-beta tag", true, UpdateService.TryParseVersionTag("v2.10.1-beta", out var v2101));
AssertEqual("IsNewer v2.10.1 > v2.5.0", true, UpdateService.IsNewerVersion(v2101, v250));
AssertEqual("IsNewer v2.5.0 > v2.5.0 is false", false, UpdateService.IsNewerVersion(v250, v250));
var sampleAssets = new List<ReleaseAssetInfo>
{
    new("AmLichVietNam-2.6.0-Windows-x64.exe", "https://example.com/win.exe", 5_000_000),
    new("AmLichVietNam-2.6.0-Windows-Standalone-x64.exe", "https://example.com/win-standalone.exe", 160_000_000),
    new("AmLichVietNam-2.6.0-Ubuntu-amd64.deb", "https://example.com/ubuntu.deb", 45_000_000)
};
AssertEqual("SelectBestAsset Linux picks .deb", "AmLichVietNam-2.6.0-Ubuntu-amd64.deb",
    UpdateService.SelectBestAsset(sampleAssets, isLinux: true, preferWindowsStandalone: false)?.Name);
AssertEqual("SelectBestAsset Windows compact picks light .exe", "AmLichVietNam-2.6.0-Windows-x64.exe",
    UpdateService.SelectBestAsset(sampleAssets, isLinux: false, preferWindowsStandalone: false)?.Name);
AssertEqual("SelectBestAsset Windows standalone picks standalone .exe", "AmLichVietNam-2.6.0-Windows-Standalone-x64.exe",
    UpdateService.SelectBestAsset(sampleAssets, isLinux: false, preferWindowsStandalone: true)?.Name);

string mockGhJson = """
{
  "tag_name": "v2.6.0",
  "name": "Am Lich v2.6.0",
  "body": "Test release notes",
  "html_url": "https://github.com/phuonglam505/AmLichVietNam/releases/tag/v2.6.0",
  "published_at": "2026-12-26T00:00:00Z",
  "assets": [
    { "name": "AmLichVietNam-2.6.0-Ubuntu-amd64.deb", "browser_download_url": "https://example.com/u.deb", "size": 45000000 }
  ]
}
""";
var parsedUpdate = UpdateService.ParseGitHubReleaseJson(mockGhJson, isLinux: true, preferWindowsStandalone: false);
AssertEqual("ParseGitHubReleaseJson tag", "v2.6.0", parsedUpdate?.TagName);
AssertEqual("ParseGitHubReleaseJson asset", "AmLichVietNam-2.6.0-Ubuntu-amd64.deb", parsedUpdate?.RecommendedAsset?.Name);

// 16. Vietnamese Proverb Service & Astronomical Moon Phase Service (Hướng 1 Cultural Shapes)
AssertEqual("Proverb collection has >= 365 entries", true, VietnameseProverbService.Count >= 365);
AssertEqual("Proverb collection has zero duplicates", VietnameseProverbService.Count,
    VietnameseProverbService.All.Select(p => p.Text).Distinct(StringComparer.OrdinalIgnoreCase).Count());
var tet2026 = new DateTime(2026, 2, 17); // Mùng 1 Tết Bính Ngọ
var tetProverb = VietnameseProverbService.GetForDate(tet2026, LunarCalendarEngine.GetLunarDate(tet2026));
AssertEqual("Tet proverb is dedicated holiday couplet", "Chúc Tết Nguyên Đán", tetProverb.Source);
var sep2 = new DateTime(2026, 9, 2);
var sep2Proverb = VietnameseProverbService.GetForDate(sep2, LunarCalendarEngine.GetLunarDate(sep2));
AssertEqual("Sep 2 proverb mentions Quoc khanh", true, sep2Proverb.Source.Contains("2/9"));
var nov24 = new DateTime(2026, 11, 24);
var nov24Proverb = VietnameseProverbService.GetForDate(nov24, LunarCalendarEngine.GetLunarDate(nov24));
AssertEqual("Nov 24 proverb is Culture Day", true, nov24Proverb.Source.Contains("24/11"));
var ordinaryDay = new DateTime(2026, 5, 12);
var ordinaryProverb = VietnameseProverbService.GetForDate(ordinaryDay, LunarCalendarEngine.GetLunarDate(ordinaryDay));
AssertEqual("Ordinary day proverb non-empty", true, !string.IsNullOrWhiteSpace(ordinaryProverb.Text));

// Moon Phase: Mùng 1 (17/02/2026) = New Moon (~0..5%), Rằm tháng Giêng (03/03/2026) = Full Moon (>=96%)
var newMoonInfo = LunarPhaseService.GetPhaseInfo(tet2026);
AssertEqual("Mung 1 DaysToNewMoon is 0", 0, newMoonInfo.DaysToNewMoon);
AssertEqual("Mung 1 illumination is low (<= 6%)", true, newMoonInfo.IlluminationPercent <= 6.0);
AssertEqual("Mung 1 phase name is Trang non", true, newMoonInfo.PhaseNameVi.Contains("Trăng non"));

var ramThangGieng = new DateTime(2026, 3, 3); // 15/1 ÂL 2026
var fullMoonInfo = LunarPhaseService.GetPhaseInfo(ramThangGieng);
AssertEqual("Ram DaysToFullMoon is 0", 0, fullMoonInfo.DaysToFullMoon);
AssertEqual("Ram illumination is near full (>= 96%)", true, fullMoonInfo.IlluminationPercent >= 96.0);
AssertEqual("Ram phase name is Trang tron", true, fullMoonInfo.PhaseNameVi.Contains("Trăng tròn"));

// Verify SVG lit path generator across all key phases (New, Waxing Crescent, First Quarter, Full, Waning Gibbous, Waning Crescent)
AssertEqual("Moon SVG empty at phase 0.0", string.Empty, LunarPhaseService.BuildLitMoonPathData(69, 69, 52, 0.0));
AssertEqual("Moon SVG valid at waxing crescent 0.15", true, LunarPhaseService.BuildLitMoonPathData(69, 69, 52, 0.15).StartsWith("M "));
AssertEqual("Moon SVG valid at first quarter 0.25", true, LunarPhaseService.BuildLitMoonPathData(69, 69, 52, 0.25).Contains(" A "));
AssertEqual("Moon SVG valid at full moon 0.50", true, LunarPhaseService.BuildLitMoonPathData(69, 69, 52, 0.50).EndsWith(" Z"));
AssertEqual("Moon SVG valid at waning gibbous 0.65", true, LunarPhaseService.BuildLitMoonPathData(69, 69, 52, 0.65).EndsWith(" Z"));
AssertEqual("Moon SVG valid at waning crescent 0.85", true, LunarPhaseService.BuildLitMoonPathData(69, 69, 52, 0.85).EndsWith(" Z"));

Console.WriteLine($"\nSummary: {passed} passed, {failed} failed.");
return failed == 0 ? 0 : 1;
