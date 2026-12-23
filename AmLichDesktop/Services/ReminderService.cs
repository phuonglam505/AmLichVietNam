using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using AmLichDesktop.Models;

namespace AmLichDesktop.Services;

public sealed class ReminderService : IDisposable
{
    private string _storagePath;
    private readonly object _syncLock = new();
    private readonly List<ReminderItem> _reminders = [];
    private FileSystemWatcher? _watcher;
    private DateTime _lastSelfWriteUtc = DateTime.MinValue;

    public event Action? ExternalChangeDetected;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public ReminderService(string? customStoragePath = null, string? customFolder = null)
    {
        if (!string.IsNullOrWhiteSpace(customStoragePath))
        {
            _storagePath = customStoragePath;
        }
        else if (!string.IsNullOrWhiteSpace(customFolder))
        {
            _storagePath = Path.Combine(customFolder.Trim(), "reminders.json");
        }
        else
        {
            _storagePath = GetPortableStoragePath();
            MigrateLegacyAppDataIfNeeded(_storagePath);
        }

        Load();
        StartWatcher();
    }

    public string StoragePath => _storagePath;
    public string StorageDirectory => Path.GetDirectoryName(_storagePath) ?? string.Empty;

    public void SwitchStorageFolder(string? customFolder)
    {
        string newPath = string.IsNullOrWhiteSpace(customFolder)
            ? GetPortableStoragePath()
            : Path.Combine(customFolder.Trim(), "reminders.json");

        if (string.Equals(newPath, _storagePath, StringComparison.OrdinalIgnoreCase))
            return;

        // Snapshot current reminders before switching, then merge cleanly with any existing file at destination
        List<ReminderItem> previousItems;
        lock (_syncLock)
        {
            previousItems = _reminders.ToList();
            _storagePath = newPath;
        }

        if (File.Exists(_storagePath))
        {
            Load();
            MergeFromCloud(previousItems);
        }
        else
        {
            Save();
        }

        StartWatcher();
    }

    private void StartWatcher()
    {
        StopWatcher();
        try
        {
            string? dir = Path.GetDirectoryName(_storagePath);
            string fileName = Path.GetFileName(_storagePath);
            if (string.IsNullOrWhiteSpace(dir) || string.IsNullOrWhiteSpace(fileName)) return;

            Directory.CreateDirectory(dir);
            _watcher = new FileSystemWatcher(dir, fileName)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
                EnableRaisingEvents = true
            };
            _watcher.Changed += OnWatcherEvent;
            _watcher.Created += OnWatcherEvent;
            _watcher.Renamed += OnWatcherEvent;
        }
        catch
        {
            // Ignore watcher setup issues on unsupported virtual drives
        }
    }

    private void OnWatcherEvent(object sender, FileSystemEventArgs e)
    {
        if ((DateTime.UtcNow - _lastSelfWriteUtc).TotalMilliseconds < 900)
            return;

        Task.Run(async () =>
        {
            await Task.Delay(350);
            Load();
            ExternalChangeDetected?.Invoke();
        });
    }

    private void StopWatcher()
    {
        if (_watcher is not null)
        {
            _watcher.EnableRaisingEvents = false;
            _watcher.Dispose();
            _watcher = null;
        }
    }

    public void Dispose() => StopWatcher();

    public static string GetPortableStoragePath()
    {
        string? exeDir = !string.IsNullOrWhiteSpace(Environment.ProcessPath)
            ? Path.GetDirectoryName(Environment.ProcessPath)
            : null;
        string appDir = !string.IsNullOrWhiteSpace(exeDir) ? exeDir : AppContext.BaseDirectory;

        // 1. Ubuntu Snap Store sandbox: store in $SNAP_USER_COMMON so reminders survive Snap upgrades
        string? snapUserCommon = Environment.GetEnvironmentVariable("SNAP_USER_COMMON");
        if (OperatingSystem.IsLinux() && !string.IsNullOrWhiteSpace(snapUserCommon))
        {
            return Path.Combine(snapUserCommon, "reminders.json");
        }

        // 2. System-wide read-only installs on Linux (/opt/, /usr/, /snap/) -> writable XDG config dir
        if (OperatingSystem.IsLinux() &&
            (appDir.StartsWith("/opt/", StringComparison.Ordinal) ||
             appDir.StartsWith("/usr/", StringComparison.Ordinal) ||
             appDir.StartsWith("/snap/", StringComparison.Ordinal)))
        {
            string baseConfig = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(baseConfig))
            {
                baseConfig = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
            }
            return Path.Combine(baseConfig, "AmLichDesktop", "reminders.json");
        }

        // 3. Microsoft Store (MSIX in WindowsApps) or Program Files read-only installs -> writable %AppData%
        if (OperatingSystem.IsWindows() &&
            (appDir.Contains("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase) ||
             appDir.Contains("\\Program Files\\", StringComparison.OrdinalIgnoreCase) ||
             appDir.Contains("\\Program Files (x86)\\", StringComparison.OrdinalIgnoreCase)))
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AmLichDesktop",
                "reminders.json");
        }

        return Path.Combine(appDir, "reminders.json");
    }

    private static void MigrateLegacyAppDataIfNeeded(string localPath)
    {
        try
        {
            if (File.Exists(localPath)) return;

            string legacyPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AmLichDesktop",
                "reminders.json");

            if (File.Exists(legacyPath))
            {
                string? dir = Path.GetDirectoryName(localPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.Copy(legacyPath, localPath, overwrite: false);
            }
        }
        catch
        {
            // Ignore migration errors
        }
    }

    public IReadOnlyList<ReminderItem> AllReminders
    {
        get { lock (_syncLock) return _reminders.Where(r => !r.IsDeleted).ToList(); }
    }

    public IReadOnlyList<ReminderItem> RawRemindersIncludingDeleted
    {
        get { lock (_syncLock) return _reminders.ToList(); }
    }

    public void Load()
    {
        string path;
        lock (_syncLock) path = _storagePath;

        if (!File.Exists(path))
        {
            lock (_syncLock) _reminders.Clear();
            return;
        }

        // Read & parse into a local list BEFORE mutating _reminders so transient Drive/OneDrive locks NEVER wipe memory!
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var sr = new StreamReader(fs);
                string json = sr.ReadToEnd();
                if (string.IsNullOrWhiteSpace(json)) return;

                var loaded = JsonSerializer.Deserialize<List<ReminderItem>>(json, JsonOptions);
                if (loaded is not null)
                {
                    lock (_syncLock)
                    {
                        _reminders.Clear();
                        _reminders.AddRange(loaded);
                    }
                }
                return;
            }
            catch (IOException) when (attempt < 2)
            {
                Thread.Sleep(120);
            }
            catch
            {
                // Preserve existing in-memory reminders if file is temporarily locked or unreadable
                return;
            }
        }
    }

    public void Save()
    {
        try
        {
            string path;
            string json;
            lock (_syncLock)
            {
                path = _storagePath;
                json = JsonSerializer.Serialize(_reminders, JsonOptions);
            }

            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            _lastSelfWriteUtc = DateTime.UtcNow;
            // Atomic temp-file write + replace prevents 0-byte corruption on abrupt power loss or cloud sync collision
            string tmpPath = path + ".tmp";
            File.WriteAllText(tmpPath, json);
            File.Move(tmpPath, path, overwrite: true);
        }
        catch
        {
            // Ignore write failures
        }
    }

    public ReminderItem Add(ReminderItem item)
    {
        if (string.IsNullOrWhiteSpace(item.Id))
        {
            item.Id = Guid.NewGuid().ToString("N");
        }
        item.IsDeleted = false;
        item.UpdatedAtUtc = DateTime.UtcNow;
        lock (_syncLock)
        {
            _reminders.Add(item);
        }
        Save();
        return item;
    }

    public bool Update(
        string id,
        string title,
        ReminderCalendarType calendarType,
        ReminderRecurrence recurrence,
        int year,
        int month,
        int day,
        bool isLeapMonth,
        string? remindTime,
        string? lastNotifiedDate)
    {
        lock (_syncLock)
        {
            var item = _reminders.FirstOrDefault(r => r.Id == id && !r.IsDeleted);
            if (item is null) return false;

            item.Title = title;
            item.CalendarType = calendarType;
            item.Recurrence = recurrence;
            item.Year = year;
            item.Month = month;
            item.Day = day;
            item.IsLeapMonth = isLeapMonth;
            item.RemindTime = remindTime;
            item.LastNotifiedDate = lastNotifiedDate;
            item.UpdatedAtUtc = DateTime.UtcNow;
        }
        Save();
        return true;
    }

    public bool Delete(string id)
    {
        lock (_syncLock)
        {
            var item = _reminders.FirstOrDefault(r => r.Id == id && !r.IsDeleted);
            if (item is null) return false;

            item.IsDeleted = true;
            item.UpdatedAtUtc = DateTime.UtcNow;
        }
        Save();
        return true;
    }

    public void SetCompleted(string id, bool completed)
    {
        lock (_syncLock)
        {
            var item = _reminders.FirstOrDefault(r => r.Id == id && !r.IsDeleted);
            if (item is null) return;
            item.IsCompleted = completed;
            item.UpdatedAtUtc = DateTime.UtcNow;
        }
        Save();
    }

    public void SetGoogleCalendarEventId(string id, string? eventId)
    {
        lock (_syncLock)
        {
            var item = _reminders.FirstOrDefault(r => r.Id == id);
            if (item is null) return;
            item.GoogleCalendarEventId = eventId;
        }
        Save();
    }

    /// <summary>
    /// Two-way last-write-wins merge between local reminders and Google Drive cloud reminders.
    /// Returns true if local state changed and was saved.
    /// </summary>
    public bool MergeFromCloud(IEnumerable<ReminderItem> cloudReminders)
    {
        bool changed = false;
        lock (_syncLock)
        {
            var localById = _reminders.ToDictionary(r => r.Id, StringComparer.OrdinalIgnoreCase);

            foreach (var cloud in cloudReminders)
            {
                if (string.IsNullOrWhiteSpace(cloud.Id)) continue;

                if (!localById.TryGetValue(cloud.Id, out var local))
                {
                    _reminders.Add(cloud);
                    localById[cloud.Id] = cloud;
                    changed = true;
                }
                else if (cloud.UpdatedAtUtc > local.UpdatedAtUtc)
                {
                    local.Title = cloud.Title;
                    local.Note = cloud.Note;
                    local.CalendarType = cloud.CalendarType;
                    local.Recurrence = cloud.Recurrence;
                    local.Year = cloud.Year;
                    local.Month = cloud.Month;
                    local.Day = cloud.Day;
                    local.IsLeapMonth = cloud.IsLeapMonth;
                    local.RemindTime = cloud.RemindTime;
                    local.IsCompleted = cloud.IsCompleted;
                    local.IsDeleted = cloud.IsDeleted;
                    local.UpdatedAtUtc = cloud.UpdatedAtUtc;
                    if (!string.IsNullOrWhiteSpace(cloud.GoogleCalendarEventId))
                    {
                        local.GoogleCalendarEventId = cloud.GoogleCalendarEventId;
                    }
                    changed = true;
                }
                else if (string.IsNullOrWhiteSpace(local.GoogleCalendarEventId) &&
                         !string.IsNullOrWhiteSpace(cloud.GoogleCalendarEventId))
                {
                    local.GoogleCalendarEventId = cloud.GoogleCalendarEventId;
                    changed = true;
                }
            }
        }

        if (changed)
        {
            Save();
        }
        return changed;
    }

    public string ExportJson()
    {
        lock (_syncLock) return JsonSerializer.Serialize(_reminders, JsonOptions);
    }

    public static List<ReminderItem> ParseJson(string json)
    {
        return JsonSerializer.Deserialize<List<ReminderItem>>(json, JsonOptions) ?? [];
    }

    public void MarkNotifiedToday(string id, DateTime today)
    {
        lock (_syncLock)
        {
            var item = _reminders.FirstOrDefault(r => r.Id == id);
            if (item is null) return;
            item.LastNotifiedDate = today.ToString("yyyy-MM-dd");
        }
        Save();
    }

    public List<ReminderItem> GetRemindersForDate(DateTime solarDate, LunarDate lunarDate)
    {
        lock (_syncLock)
        {
            return _reminders
                .Where(r => !r.IsDeleted && MatchesDate(r, solarDate, lunarDate))
                .OrderBy(r => r.IsCompleted)
                .ThenBy(r => string.IsNullOrWhiteSpace(r.RemindTime) ? "99:99" : r.RemindTime)
                .ThenBy(r => r.Title, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
    }

    public List<ReminderDisplayItem> GetDisplayReminders(
        ReminderViewFilter filter,
        DateTime referenceSolarDate,
        LunarDate referenceLunarDate)
    {
        DateTime today = DateTime.Today;
        switch (filter)
        {
            case ReminderViewFilter.All:
                List<ReminderItem> snapshot;
                lock (_syncLock)
                {
                    snapshot = _reminders
                        .Where(r => !r.IsDeleted)
                        .OrderBy(r => r.IsCompleted)
                        .ThenBy(r => r.Year)
                        .ThenBy(r => r.Month)
                        .ThenBy(r => r.Day)
                        .ThenBy(r => string.IsNullOrWhiteSpace(r.RemindTime) ? "99:99" : r.RemindTime)
                        .ToList();
                }

                return snapshot
                    .Select(r => new ReminderDisplayItem
                    {
                        Item = r,
                        Subtitle = string.IsNullOrWhiteSpace(r.RemindTime)
                            ? r.ScheduleDateSummary
                            : $"⏰ {r.RemindTime} · {r.ScheduleDateSummary}",
                        CountdownBadge = FormatRelativeCountdown(ResolveNextOccurrenceDate(r, today), today)
                    })
                    .ToList();

            case ReminderViewFilter.ByWeek:
                var (weekStart, _) = GetWeekBounds(referenceSolarDate);
                var results = new List<ReminderDisplayItem>();
                for (int offset = 0; offset < 7; offset++)
                {
                    DateTime day = weekStart.AddDays(offset);
                    LunarDate dayLunar = LunarCalendarEngine.GetLunarDate(day);
                    string shortWd = day.DayOfWeek switch
                    {
                        DayOfWeek.Monday => "T2",
                        DayOfWeek.Tuesday => "T3",
                        DayOfWeek.Wednesday => "T4",
                        DayOfWeek.Thursday => "T5",
                        DayOfWeek.Friday => "T6",
                        DayOfWeek.Saturday => "T7",
                        DayOfWeek.Sunday => "CN",
                        _ => string.Empty
                    };

                    string? countdown = FormatRelativeCountdown(day, today);
                    foreach (var r in GetRemindersForDate(day, dayLunar))
                    {
                        results.Add(new ReminderDisplayItem
                        {
                            Item = r,
                            Subtitle = $"{shortWd} {day:dd/MM} · {r.MetaDisplay}",
                            CountdownBadge = countdown
                        });
                    }
                }
                return results;

            case ReminderViewFilter.ByDay:
            default:
                return GetRemindersForDate(referenceSolarDate, referenceLunarDate)
                    .Select(r => new ReminderDisplayItem
                    {
                        Item = r,
                        Subtitle = r.MetaDisplay
                    })
                    .ToList();
        }
    }

    public static DateTime? ResolveNextOccurrenceDate(ReminderItem item, DateTime fromDate)
    {
        DateTime today = fromDate.Date;
        try
        {
            if (item.Recurrence == ReminderRecurrence.None)
            {
                if (item.CalendarType == ReminderCalendarType.Solar)
                {
                    int maxD = DateTime.DaysInMonth(Math.Clamp(item.Year, 1900, 2100), Math.Clamp(item.Month, 1, 12));
                    return new DateTime(Math.Clamp(item.Year, 1900, 2100), Math.Clamp(item.Month, 1, 12), Math.Clamp(item.Day, 1, maxD));
                }
                return LunarCalendarEngine.ConvertLunar2Solar(Math.Clamp(item.Day, 1, 30), Math.Clamp(item.Month, 1, 12), Math.Clamp(item.Year, 1900, 2100), item.IsLeapMonth);
            }

            // For Monthly / Yearly recurring items, scan forward cleanly up to 370 days
            int maxScan = item.Recurrence == ReminderRecurrence.Monthly ? 35 : 370;
            for (int offset = 0; offset <= maxScan; offset++)
            {
                DateTime probe = today.AddDays(offset);
                LunarDate lunar = LunarCalendarEngine.GetLunarDate(probe);
                if (MatchesDate(item, probe, lunar))
                {
                    return probe;
                }
            }
        }
        catch
        {
            // Ignore out-of-range dates
        }
        return null;
    }

    public static string? FormatRelativeCountdown(DateTime? targetDate, DateTime today)
    {
        if (!targetDate.HasValue) return null;
        int delta = (targetDate.Value.Date - today.Date).Days;
        return delta switch
        {
            0 => "Hôm nay",
            1 => "Ngày mai",
            2 => "Ngày kia",
            > 2 and <= 60 => $"Còn {delta} ngày",
            -1 => "Hôm qua",
            < -1 and >= -30 => $"Quá {-delta} ngày",
            _ => null
        };
    }

    public static (DateTime WeekStart, DateTime WeekEnd) GetWeekBounds(DateTime date)
    {
        int offsetFromMonday = ((int)date.DayOfWeek + 6) % 7;
        DateTime start = date.Date.AddDays(-offsetFromMonday);
        return (start, start.AddDays(6));
    }

    public bool HasRemindersForDate(DateTime solarDate, LunarDate lunarDate)
    {
        lock (_syncLock)
        {
            return _reminders.Any(r => !r.IsDeleted && MatchesDate(r, solarDate, lunarDate));
        }
    }

    public List<ReminderItem> GetDueNotifications(DateTime now, LunarDate todayLunar)
    {
        string todayKey = now.ToString("yyyy-MM-dd");
        var due = new List<ReminderItem>();

        foreach (var item in GetRemindersForDate(now.Date, todayLunar))
        {
            if (item.IsCompleted && item.Recurrence == ReminderRecurrence.None)
                continue;

            if (item.LastNotifiedDate == todayKey)
                continue;

            if (TryParseTime(item.RemindTime, out TimeSpan targetTime))
            {
                if (now.TimeOfDay >= targetTime)
                {
                    due.Add(item);
                }
            }
            else if (now.Hour >= 7)
            {
                // All-day reminders notify once in the morning (from 07:00 onward)
                due.Add(item);
            }
        }

        return due;
    }

    public static bool MatchesDate(ReminderItem item, DateTime solarDate, LunarDate lunarDate)
    {
        if (item.CalendarType == ReminderCalendarType.Solar)
        {
            return item.Recurrence switch
            {
                // Clamp day 29/30/31 to the last day of shorter Solar months (e.g., Feb, Apr, Jun, Sep, Nov)
                ReminderRecurrence.Monthly => solarDate.Day == Math.Min(item.Day, DateTime.DaysInMonth(solarDate.Year, solarDate.Month)),
                ReminderRecurrence.Yearly => solarDate.Month == item.Month &&
                                             solarDate.Day == Math.Min(item.Day, DateTime.DaysInMonth(solarDate.Year, solarDate.Month)),
                _ => solarDate.Year == item.Year && solarDate.Month == item.Month && solarDate.Day == item.Day
            };
        }

        // Lunar calendar matching with smart end-of-month clamping (e.g. ngày 30 ÂL fires on ngày 29 in a 29-day short lunar month!)
        bool IsShortLunarMonthEnd()
        {
            if (lunarDate.Day != 29) return false;
            var nextDay = solarDate.AddDays(1);
            var nextLunar = LunarCalendarEngine.ConvertSolar2Lunar(nextDay.Day, nextDay.Month, nextDay.Year);
            return nextLunar.LunarDay == 1;
        }

        return item.Recurrence switch
        {
            ReminderRecurrence.Monthly => !lunarDate.IsLeapMonth &&
                                          (lunarDate.Day == item.Day || (item.Day == 30 && IsShortLunarMonthEnd())),
            ReminderRecurrence.Yearly => !lunarDate.IsLeapMonth && lunarDate.Month == item.Month &&
                                         (lunarDate.Day == item.Day || (item.Day == 30 && IsShortLunarMonthEnd())),
            _ => lunarDate.Year == item.Year
                 && lunarDate.Month == item.Month
                 && lunarDate.Day == item.Day
                 && lunarDate.IsLeapMonth == item.IsLeapMonth
        };
    }

    /// <summary>
    /// Returns true when a newly created reminder would otherwise fire immediately on creation
    /// (e.g., an all-day reminder created today after 07:00, or a timed reminder whose clock time
    /// has already passed today). Future times today or future dates return false so they alert on schedule.
    /// </summary>
    public static bool ShouldSuppressImmediateAlertOnCreate(ReminderItem item, DateTime now, LunarDate todayLunar)
    {
        if (!MatchesDate(item, now.Date, todayLunar))
            return false;

        if (TryParseTime(item.RemindTime, out TimeSpan targetTime))
        {
            return targetTime <= now.TimeOfDay;
        }

        return now.Hour >= 7;
    }

    public static bool TryParseTime(string? text, out TimeSpan time)
    {
        time = default;
        if (string.IsNullOrWhiteSpace(text)) return false;

        string trimmed = text.Trim().Replace('h', ':').Replace('H', ':').Replace('.', ':');
        if (trimmed.EndsWith(':')) trimmed += "00";

        if (TimeSpan.TryParseExact(trimmed, ["hh\\:mm", "h\\:mm", "hh\\:m", "h\\:m"], CultureInfo.InvariantCulture, out var parsed)
            && parsed >= TimeSpan.Zero && parsed < TimeSpan.FromHours(24))
        {
            time = parsed;
            return true;
        }
        if (DateTime.TryParseExact(trimmed, ["HH:mm", "H:mm", "HH:m", "H:m"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
        {
            time = dt.TimeOfDay;
            return true;
        }
        return false;
    }
}
