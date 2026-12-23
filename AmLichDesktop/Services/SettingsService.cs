using System.IO;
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
    private const string StartupValueName = "AmLichDesktop";

    private static readonly string SettingsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AmLichDesktop");

    private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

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
                    // Allow full 0%–100% background opacity (including 0% transparent & Frosted Glass modes!)
                    settings.Opacity = Math.Clamp(settings.Opacity, 0.0, 1.0);
                    settings.TextOpacity = Math.Clamp(settings.TextOpacity, 0.25, 1.0);
                    settings.BackgroundOpacity = Math.Clamp(settings.BackgroundOpacity, 0.15, 0.85);
                    settings.CelebrationVolume = Math.Clamp(settings.CelebrationVolume, 0.10, 1.0);
                    settings.StartWithWindows = IsStartupEnabled();
                    return settings;
                }
            }
        }
        catch
        {
            // Fall back to default settings if config file is corrupted
        }

        return new AppSettings
        {
            StartWithWindows = IsStartupEnabled()
        };
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            string json = JsonSerializer.Serialize(settings, JsonOptions);
            // Atomic temp-file write + replace prevents 0-byte corruption on abrupt shutdown/power loss
            string tmpPath = SettingsPath + ".tmp";
            File.WriteAllText(tmpPath, json);
            File.Move(tmpPath, SettingsPath, overwrite: true);
        }
        catch
        {
            // Ignore disk write errors to keep desktop widget resilient
        }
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

    public static bool IsStartupEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RegistryRunKey, writable: false);
            return key?.GetValue(StartupValueName) is string val && !string.IsNullOrWhiteSpace(val);
        }
        catch
        {
            return false;
        }
    }

    public static void SetStartupEnabled(bool enable)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RegistryRunKey, writable: true);
            if (key is null) return;

            if (enable)
            {
                string? exePath = Environment.ProcessPath;
                if (!string.IsNullOrWhiteSpace(exePath))
                {
                    key.SetValue(StartupValueName, $"\"{exePath}\"");
                }
            }
            else
            {
                key.DeleteValue(StartupValueName, throwOnMissingValue: false);
            }
        }
        catch
        {
            // Ignore registry permission errors
        }
    }
}
