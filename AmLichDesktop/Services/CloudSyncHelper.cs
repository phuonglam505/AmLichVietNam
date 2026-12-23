using System.Diagnostics;
using System.IO;
using AmLichDesktop.Models;

namespace AmLichDesktop.Services;

/// <summary>
/// Zero-Client-ID Google integration:
/// 1. Opens pre-filled Google Calendar event creation links directly in the user's already-signed-in browser.
/// 2. Detects local Google Drive for Desktop / OneDrive sync folders for automatic multi-PC reminders.json sync.
/// </summary>
public static class CloudSyncHelper
{
    public static string? DetectGoogleDriveFolder()
    {
        var candidates = new List<string>();

        // Google Drive for Desktop commonly mounts as G:\My Drive (or any drive letter with "My Drive" / "Drive của tôi")
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady) continue;
                string myDrive = Path.Combine(drive.RootDirectory.FullName, "My Drive");
                if (Directory.Exists(myDrive)) candidates.Add(myDrive);

                string vnDrive = Path.Combine(drive.RootDirectory.FullName, "Drive của tôi");
                if (Directory.Exists(vnDrive)) candidates.Add(vnDrive);
            }
            catch { }
        }

        string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        candidates.Add(Path.Combine(userProfile, "Google Drive", "My Drive"));
        candidates.Add(Path.Combine(userProfile, "Google Drive"));

        foreach (string dir in candidates)
        {
            if (Directory.Exists(dir))
            {
                return Path.Combine(dir, "AmLichDesktop");
            }
        }
        return null;
    }

    public static string? DetectOneDriveFolder()
    {
        string? envOneDrive = Environment.GetEnvironmentVariable("OneDrive")
                              ?? Environment.GetEnvironmentVariable("OneDriveConsumer");
        if (!string.IsNullOrWhiteSpace(envOneDrive) && Directory.Exists(envOneDrive))
        {
            return Path.Combine(envOneDrive, "AmLichDesktop");
        }

        string fallback = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "OneDrive");
        return Directory.Exists(fallback) ? Path.Combine(fallback, "AmLichDesktop") : null;
    }

    public static string BuildGoogleCalendarEventUrl(ReminderItem item)
    {
        DateTime solarDate = ResolveTargetSolarDate(item);
        string title = $"[Âm Lịch] {item.Title}";
        string details = $"Tạo từ Âm Lịch Desktop · {item.ScheduleDateSummary}";

        string datesParam;
        if (ReminderService.TryParseTime(item.RemindTime, out TimeSpan time))
        {
            DateTime startLocal = solarDate.Date + time;
            DateTime endLocal = startLocal.AddMinutes(30);
            datesParam = $"{startLocal:yyyyMMdd'T'HHmmss}/{endLocal:yyyyMMdd'T'HHmmss}";
        }
        else
        {
            datesParam = $"{solarDate:yyyyMMdd}/{solarDate.AddDays(1):yyyyMMdd}";
        }

        string url =
            "https://calendar.google.com/calendar/render?action=TEMPLATE" +
            $"&text={Uri.EscapeDataString(title)}" +
            $"&dates={Uri.EscapeDataString(datesParam)}" +
            $"&details={Uri.EscapeDataString(details)}" +
            "&ctz=Asia%2FHo_Chi_Minh";

        if (item.CalendarType == ReminderCalendarType.Solar)
        {
            string? recur = item.Recurrence switch
            {
                ReminderRecurrence.Monthly => "RRULE:FREQ=MONTHLY",
                ReminderRecurrence.Yearly => "RRULE:FREQ=YEARLY",
                _ => null
            };
            if (!string.IsNullOrEmpty(recur))
            {
                url += $"&recur={Uri.EscapeDataString(recur)}";
            }
        }

        return url;
    }

    public static bool OpenInGoogleCalendar(ReminderItem item)
    {
        try
        {
            string url = BuildGoogleCalendarEventUrl(item);
            if (OperatingSystem.IsLinux())
            {
                Process.Start(new ProcessStartInfo("xdg-open", url) { UseShellExecute = false });
            }
            else
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static DateTime ResolveTargetSolarDate(ReminderItem item)
    {
        try
        {
            if (item.CalendarType == ReminderCalendarType.Solar)
            {
                int year = Math.Clamp(item.Year > 0 ? item.Year : DateTime.Today.Year, 1900, 2100);
                int month = Math.Clamp(item.Month, 1, 12);
                int day = Math.Clamp(item.Day, 1, DateTime.DaysInMonth(year, month));
                return new DateTime(year, month, day);
            }

            int lYear = item.Year > 0 ? item.Year : LunarCalendarEngine.GetLunarDate(DateTime.Today).Year;
            return LunarCalendarEngine.ConvertLunar2Solar(item.Day, item.Month, lYear, item.IsLeapMonth);
        }
        catch
        {
            return DateTime.Today;
        }
    }
}
