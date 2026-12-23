using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using AmLichDesktop.Models;

namespace AmLichUbuntu.Services;

/// <summary>
/// Cross-platform backup payload compatible with Windows AmLichDesktop v2.4.0+.
/// </summary>
public sealed class AppBackupPayload
{
    public string App { get; set; } = "AmLichDesktop";
    public string ExportedAtUtc { get; set; } = DateTime.UtcNow.ToString("O");
    public AppSettings Settings { get; set; } = new();
    public List<ReminderItem> Reminders { get; set; } = [];
}

public static class LinuxSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static string ConfigDir
    {
        get
        {
            // Ubuntu Snap Store: use $SNAP_USER_COMMON so settings persist across Snap revisions
            string? snapCommon = Environment.GetEnvironmentVariable("SNAP_USER_COMMON");
            if (OperatingSystem.IsLinux() && !string.IsNullOrWhiteSpace(snapCommon))
            {
                return snapCommon;
            }

            string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(baseDir))
            {
                baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
            }
            return Path.Combine(baseDir, "AmLichDesktop");
        }
    }

    public static string SettingsFilePath => Path.Combine(ConfigDir, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                string json = File.ReadAllText(SettingsFilePath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null)
                {
                    ClampSettings(loaded);
                    loaded.Win11WidgetOnlyMode = false;
                    return loaded;
                }
            }
        }
        catch { }

        return new AppSettings
        {
            Win11WidgetOnlyMode = false,
            Theme = WidgetTheme.VanNienGreen,
            DisplayMode = WidgetDisplayMode.ClockRemindersAndWeather,
            BackgroundMode = WidgetBackgroundMode.None
        };
    }

    private static void ClampSettings(AppSettings s)
    {
        s.Opacity = Math.Clamp(s.Opacity, 0.0, 1.0);
        s.TextOpacity = Math.Clamp(s.TextOpacity, 0.25, 1.0);
        s.BackgroundOpacity = Math.Clamp(s.BackgroundOpacity, 0.15, 0.85);
        s.CelebrationVolume = Math.Clamp(s.CelebrationVolume, 0.10, 1.0);
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(ConfigDir);
            string json = JsonSerializer.Serialize(settings, JsonOptions);
            // Atomic temp-file write + replace prevents 0-byte corruption on abrupt power loss
            string tmpPath = SettingsFilePath + ".tmp";
            File.WriteAllText(tmpPath, json);
            File.Move(tmpPath, SettingsFilePath, overwrite: true);
        }
        catch { }
    }

    public static void ExportBackup(string targetPath, AppSettings settings, IReadOnlyList<ReminderItem> reminders)
    {
        var payload = new AppBackupPayload
        {
            ExportedAtUtc = DateTime.UtcNow.ToString("O"),
            Settings = settings,
            Reminders = reminders.ToList()
        };
        string json = JsonSerializer.Serialize(payload, JsonOptions);
        string tmpPath = targetPath + ".tmp";
        File.WriteAllText(tmpPath, json);
        File.Move(tmpPath, targetPath, overwrite: true);
    }

    public static AppBackupPayload? ImportBackup(string sourcePath)
    {
        if (!File.Exists(sourcePath)) return null;
        string json = File.ReadAllText(sourcePath);
        var payload = JsonSerializer.Deserialize<AppBackupPayload>(json, JsonOptions);
        if (payload?.Settings is null) return null;

        ClampSettings(payload.Settings);
        payload.Settings.Win11WidgetOnlyMode = false;
        return payload;
    }

    public static void SetAutostartEnabled(bool enable)
    {
        try
        {
            string autostartDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".config", "autostart");
            string desktopFile = Path.Combine(autostartDir, "amlich-desktop.desktop");

            if (!enable)
            {
                if (File.Exists(desktopFile)) File.Delete(desktopFile);
                return;
            }

            Directory.CreateDirectory(autostartDir);
            string execCmd = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SNAP"))
                ? "amlich-vietnam"
                : File.Exists("/usr/bin/amlich-vietnam")
                    ? "/usr/bin/amlich-vietnam"
                    : $"\"{Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "AmLichUbuntu")}\"";
            string iconPath = EnsureLocalIconFile();
            string content =
                "[Desktop Entry]\n" +
                "Type=Application\n" +
                "Name=Âm Lịch Việt Nam\n" +
                "Comment=Lịch Âm Dương, Thời tiết & Nhắc việc trên màn hình Desktop\n" +
                $"Exec={execCmd}\n" +
                $"Icon={iconPath}\n" +
                "Terminal=false\n" +
                "X-GNOME-Autostart-enabled=true\n";
            File.WriteAllText(desktopFile, content);
        }
        catch { }
    }

    public static (bool Success, string Message) CreateUbuntuShortcuts()
    {
        try
        {
            string exePath = File.Exists("/usr/bin/amlich-vietnam")
                ? "/usr/bin/amlich-vietnam"
                : $"\"{Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "AmLichUbuntu")}\"";
            string iconPath = EnsureLocalIconFile();
            string content =
                "[Desktop Entry]\n" +
                "Version=1.0\n" +
                "Type=Application\n" +
                "Name=Âm Lịch Việt Nam\n" +
                "GenericName=Lịch Âm Dương Desktop\n" +
                "Comment=Lịch Âm Dương, Thời tiết & Nhắc việc Việt Nam\n" +
                $"Exec={exePath}\n" +
                $"Icon={iconPath}\n" +
                "Terminal=false\n" +
                "Categories=Utility;Calendar;\n";

            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string appsDir = Path.Combine(home, ".local", "share", "applications");
            Directory.CreateDirectory(appsDir);
            string appEntry = Path.Combine(appsDir, "amlich-desktop.desktop");
            File.WriteAllText(appEntry, content);

            string desktopDir = Path.Combine(home, "Desktop");
            if (Directory.Exists(desktopDir))
            {
                string desktopEntry = Path.Combine(desktopDir, "AmLichDesktop.desktop");
                File.WriteAllText(desktopEntry, content);
                TryChmodExecutable(desktopEntry);
            }

            TryChmodExecutable(appEntry);
            return (true, "Đã tạo biểu tượng khởi chạy trong Menu ứng dụng & Desktop Ubuntu!");
        }
        catch (Exception ex)
        {
            return (false, $"Không thể tạo shortcut: {ex.Message}");
        }
    }

    private static string EnsureLocalIconFile()
    {
        string iconDest = Path.Combine(ConfigDir, "app-logo.png");
        try
        {
            Directory.CreateDirectory(ConfigDir);
            if (!File.Exists(iconDest))
            {
                using var stream = Avalonia.Platform.AssetLoader.Open(new Uri("avares://AmLichUbuntu/Assets/app-logo.png"));
                using var fs = File.Create(iconDest);
                stream.CopyTo(fs);
            }
        }
        catch { }
        return iconDest;
    }

    private static void TryChmodExecutable(string path)
    {
        if (!OperatingSystem.IsLinux()) return;
        try
        {
            Process.Start(new ProcessStartInfo("chmod", $"+x \"{path}\"") { UseShellExecute = false })?.WaitForExit(1500);
        }
        catch { }
    }
}
