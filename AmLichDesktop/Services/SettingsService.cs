using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AmLichDesktop.Models;
using Microsoft.Win32;

namespace AmLichDesktop.Services;

public sealed class AppBackupPayload
{
    public string App { get; set; } = "AmLichDesktop";
    public string ExportedAtUtc { get; set; } = DateTime.UtcNow.ToString("O");
    public AppSettings Settings { get; set; } = new();
    public List<ReminderItem> Reminders { get; set; } = [];
}

public static class SettingsService
{
    private const string RegistryRunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupApprovedRunKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string StartupApprovedFolderKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";
    private const string StartupValueName = "AmLichDesktop";
    private const string StartupShortcutName = "AmLichDesktop.lnk";
    private const string MsixAppId = "AmLichVietNam";

    private static readonly string SettingsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AmLichDesktop");

    private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFamilyName(ref int packageFamilyNameLength, StringBuilder? packageFamilyName);

    public static bool TryGetCurrentPackageFamilyName(out string packageFamilyName)
    {
        packageFamilyName = string.Empty;
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            int length = 0;
            int rc = GetCurrentPackageFamilyName(ref length, null);
            const int ErrorInsufficientBuffer = 122;
            if (rc != ErrorInsufficientBuffer || length <= 1) return false;

            var sb = new StringBuilder(length);
            rc = GetCurrentPackageFamilyName(ref length, sb);
            if (rc == 0 && sb.Length > 0)
            {
                packageFamilyName = sb.ToString();
                return true;
            }
        }
        catch { }
        return false;
    }

    public static string GetStartupShortcutPath()
    {
        string startupDir = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        return Path.Combine(startupDir, StartupShortcutName);
    }

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                string json = File.ReadAllText(SettingsPath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (settings is not null)
                {
                    settings.Opacity = Math.Clamp(settings.Opacity, 0.0, 1.0);
                    settings.TextOpacity = Math.Clamp(settings.TextOpacity, 0.25, 1.0);
                    settings.BackgroundOpacity = Math.Clamp(settings.BackgroundOpacity, 0.15, 0.85);
                    settings.CelebrationVolume = Math.Clamp(settings.CelebrationVolume, 0.10, 1.0);

                    // Self-heal startup registration if user copied app/settings to another folder or PC
                    ReconcileStartupOnLaunch(settings);
                    return settings;
                }
            }
        }
        catch
        {
            // Fall back to default settings if config file is corrupted
        }

        var fallback = new AppSettings();
        ReconcileStartupOnLaunch(fallback);
        return fallback;
    }

    /// <summary>
    /// Ensures Windows auto-start stays pointed at the CURRENT executable path even when
    /// the user moves AmLichDesktop.exe to another folder or copies settings to a new PC.
    /// </summary>
    private static void ReconcileStartupOnLaunch(AppSettings settings)
    {
        bool disabledInTaskManager = IsStartupDisabledByTaskManager();
        bool currentlyValid = IsStartupEnabledForCurrentExecutable();

        if (settings.StartWithWindows)
        {
            if (disabledInTaskManager)
            {
                // Respect explicit user disable in Windows Task Manager -> Startup Apps
                settings.StartWithWindows = false;
                return;
            }

            if (!currentlyValid)
            {
                // Auto-repair stale path or register fresh on new machine!
                SetStartupEnabled(true);
            }

            settings.StartWithWindows = IsStartupEnabled();
        }
        else if (IsStartupEntryPresent() && !disabledInTaskManager)
        {
            // Registry/Startup entry already exists (e.g. upgraded from earlier version): heal path if stale
            if (!currentlyValid) SetStartupEnabled(true);
            settings.StartWithWindows = IsStartupEnabled();
        }
        else
        {
            settings.StartWithWindows = false;
        }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            string json = JsonSerializer.Serialize(settings, JsonOptions);
            string tmpPath = SettingsPath + ".tmp";
            File.WriteAllText(tmpPath, json);
            File.Move(tmpPath, SettingsPath, overwrite: true);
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

        payload.Settings.Opacity = Math.Clamp(payload.Settings.Opacity, 0.0, 1.0);
        payload.Settings.TextOpacity = Math.Clamp(payload.Settings.TextOpacity, 0.25, 1.0);
        payload.Settings.BackgroundOpacity = Math.Clamp(payload.Settings.BackgroundOpacity, 0.15, 0.85);
        payload.Settings.CelebrationVolume = Math.Clamp(payload.Settings.CelebrationVolume, 0.10, 1.0);
        return payload;
    }

    public static string? ExtractExePathFromRunValue(string? rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue)) return null;
        string trimmed = rawValue.Trim();
        if (trimmed.StartsWith('"'))
        {
            int endQuote = trimmed.IndexOf('"', 1);
            return endQuote > 1 ? trimmed[1..endQuote].Trim() : trimmed.Trim('"');
        }

        int exeIdx = trimmed.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (exeIdx > 0)
        {
            return trimmed[..(exeIdx + 4)].Trim();
        }
        return trimmed;
    }

    /// <summary>
    /// Windows 10/11 stores Task Manager Startup Apps enable/disable state in StartupApproved binary flags:
    /// even first byte (0x02 / 0x06) = Enabled, odd first byte (0x03 / 0x01 / 0x05 / 0x07) = Disabled.
    /// </summary>
    public static bool IsStartupApprovedBytesDisabled(byte[]? data)
    {
        if (data is null || data.Length == 0) return false;
        return (data[0] & 0x01) == 1;
    }

    private static bool IsStartupDisabledByTaskManager()
    {
        try
        {
            if (IsRegistryApprovedDisabled(StartupApprovedRunKey, StartupValueName)) return true;
            if (File.Exists(GetStartupShortcutPath()) &&
                IsRegistryApprovedDisabled(StartupApprovedFolderKey, StartupShortcutName))
                return true;
        }
        catch { }
        return false;
    }

    private static bool IsRegistryApprovedDisabled(string subKeyPath, string entryName)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(subKeyPath, writable: false);
            if (key?.GetValue(entryName) is byte[] bytes)
            {
                return IsStartupApprovedBytesDisabled(bytes);
            }
        }
        catch { }
        return false;
    }

    private static void EnsureStartupApprovedEnabled(string subKeyPath, string entryName)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(subKeyPath, writable: true);
            if (key?.GetValue(entryName) is byte[] bytes && IsStartupApprovedBytesDisabled(bytes))
            {
                // Replace with clean Windows-standard Enabled flag (02 00 00 00 00 00 00 00 00 00 00 00)
                key.SetValue(entryName, new byte[] { 0x02, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, RegistryValueKind.Binary);
            }
        }
        catch { }
    }

    private static string? ReadRegisteredRunExePath()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RegistryRunKey, writable: false);
            return ExtractExePathFromRunValue(key?.GetValue(StartupValueName) as string);
        }
        catch
        {
            return null;
        }
    }

    private static bool IsStartupEntryPresent()
    {
        if (!string.IsNullOrWhiteSpace(ReadRegisteredRunExePath())) return true;
        return File.Exists(GetStartupShortcutPath());
    }

    private static bool IsStartupEnabledForCurrentExecutable()
    {
        if (IsStartupDisabledByTaskManager()) return false;

        if (TryGetCurrentPackageFamilyName(out _))
        {
            return File.Exists(GetStartupShortcutPath());
        }

        string? currentExe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(currentExe)) return false;

        string? regExe = ReadRegisteredRunExePath();
        if (!string.IsNullOrWhiteSpace(regExe) &&
            string.Equals(Path.GetFullPath(regExe), Path.GetFullPath(currentExe), StringComparison.OrdinalIgnoreCase) &&
            File.Exists(regExe))
        {
            return true;
        }

        return File.Exists(GetStartupShortcutPath());
    }

    public static bool IsStartupEnabled()
    {
        if (IsStartupDisabledByTaskManager()) return false;

        if (File.Exists(GetStartupShortcutPath()))
        {
            return true;
        }

        string? regExe = ReadRegisteredRunExePath();
        return !string.IsNullOrWhiteSpace(regExe) && File.Exists(regExe);
    }

    public static bool SetStartupEnabled(bool enable)
    {
        string shortcutPath = GetStartupShortcutPath();

        if (!enable)
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RegistryRunKey, writable: true);
                key?.DeleteValue(StartupValueName, throwOnMissingValue: false);
            }
            catch { }

            try
            {
                if (File.Exists(shortcutPath)) File.Delete(shortcutPath);
            }
            catch { }

            return true;
        }

        // Case 1: MSIX / Microsoft Store install — Registry HKCU\Run is virtualized by Windows,
        // so create a resilient Startup Folder shortcut pointing to shell:AppsFolder\<PFN>!AmLichVietNam
        // (survives all future Store version updates automatically!).
        if (TryGetCurrentPackageFamilyName(out string pfn))
        {
            try
            {
                string explorerExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
                ShortcutService.WriteCustomShortcut(
                    shortcutPath,
                    targetPath: explorerExe,
                    arguments: $"shell:AppsFolder\\{pfn}!{MsixAppId}",
                    workingDir: Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    iconPath: Environment.ProcessPath);
                EnsureStartupApprovedEnabled(StartupApprovedFolderKey, StartupShortcutName);
                return File.Exists(shortcutPath);
            }
            catch
            {
                return false;
            }
        }

        // Case 2: Standard / Portable .exe — use CreateSubKey (never null on fresh Windows accounts!),
        // clear any Task Manager Disabled flag in StartupApproved\Run, and fall back to Startup Folder .lnk
        // if Registry Run is blocked by antivirus or Group Policy.
        string? exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath)) return false;

        bool registryOk = false;
        try
        {
            using RegistryKey? key = Registry.CurrentUser.CreateSubKey(RegistryRunKey, writable: true);
            if (key is not null)
            {
                key.SetValue(StartupValueName, $"\"{exePath}\"", RegistryValueKind.String);
                EnsureStartupApprovedEnabled(StartupApprovedRunKey, StartupValueName);
                string? verify = ReadRegisteredRunExePath();
                registryOk = !string.IsNullOrWhiteSpace(verify) &&
                    string.Equals(Path.GetFullPath(verify), Path.GetFullPath(exePath), StringComparison.OrdinalIgnoreCase);
            }
        }
        catch
        {
            registryOk = false;
        }

        if (registryOk)
        {
            // Clean up any old fallback shortcut so Windows only launches one instance
            try { if (File.Exists(shortcutPath)) File.Delete(shortcutPath); } catch { }
            return true;
        }

        // Fallback: Startup Folder shortcut (.lnk) works even when HKCU\Run is restricted
        try
        {
            ShortcutService.WriteCustomShortcut(
                shortcutPath,
                targetPath: exePath,
                arguments: null,
                workingDir: Path.GetDirectoryName(exePath),
                iconPath: exePath);
            EnsureStartupApprovedEnabled(StartupApprovedFolderKey, StartupShortcutName);
            return File.Exists(shortcutPath);
        }
        catch
        {
            return false;
        }
    }
}
