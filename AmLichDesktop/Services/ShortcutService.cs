using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace AmLichDesktop.Services;

/// <summary>
/// Creates a native Windows Desktop shortcut (.lnk) pointing to the running executable
/// using built-in COM IShellLinkW + IPersistFile (zero external dependencies).
/// </summary>
public static class ShortcutService
{
    private const string ShortcutFileName = "Âm Lịch Desktop.lnk";

    [ComImport]
    [Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink
    {
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, IntPtr pfd, int fFlags);
        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
        void GetHotkey(out short pwHotkey);
        void SetHotkey(short wHotkey);
        void GetShowCmd(out int piShowCmd);
        void SetShowCmd(int iShowCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
        void Resolve(IntPtr hwnd, int fFlags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }

    public static string GetDesktopShortcutPath()
    {
        string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        return Path.Combine(desktopDir, ShortcutFileName);
    }

    public static string GetStartMenuShortcutPath()
    {
        string programsDir = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        return Path.Combine(programsDir, ShortcutFileName);
    }

    public static (bool Success, string Message) CreateDesktopShortcut(string? targetExePath = null)
    {
        try
        {
            string? exePath = string.IsNullOrWhiteSpace(targetExePath)
                ? Environment.ProcessPath
                : targetExePath;

            if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
            {
                return (false, "Không tìm thấy đường dẫn file ứng dụng (.exe).");
            }

            string desktopPath = GetDesktopShortcutPath();
            WriteShortcut(desktopPath, exePath);

            bool startMenuCreated = false;
            try
            {
                string startMenuPath = GetStartMenuShortcutPath();
                string? startDir = Path.GetDirectoryName(startMenuPath);
                if (!string.IsNullOrEmpty(startDir)) Directory.CreateDirectory(startDir);
                WriteShortcut(startMenuPath, exePath);
                startMenuCreated = true;
            }
            catch
            {
                // Desktop shortcut succeeded even if Start Menu path is restricted
            }

            string msg = startMenuCreated
                ? $"Đã tạo shortcut \"{ShortcutFileName}\" ngoài Desktop và trong Start Menu (có thể tìm bằng Windows Search)!"
                : $"Đã tạo shortcut \"{ShortcutFileName}\" ngoài màn hình Desktop!";
            return (true, msg);
        }
        catch (Exception ex)
        {
            return (false, $"Không thể tạo shortcut: {ex.Message}");
        }
    }

    private static void WriteShortcut(string shortcutPath, string exePath)
    {
        WriteCustomShortcut(
            shortcutPath,
            targetPath: exePath,
            arguments: null,
            workingDir: Path.GetDirectoryName(exePath),
            iconPath: exePath);
    }

    public static void WriteCustomShortcut(
        string shortcutPath,
        string targetPath,
        string? arguments = null,
        string? workingDir = null,
        string? iconPath = null,
        string description = "Âm Lịch Việt Nam đặt trên màn hình Desktop")
    {
        string? dir = Path.GetDirectoryName(shortcutPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var link = (IShellLinkW)new ShellLink();
        try
        {
            link.SetPath(targetPath);
            if (!string.IsNullOrEmpty(arguments))
            {
                link.SetArguments(arguments);
            }
            if (!string.IsNullOrEmpty(workingDir))
            {
                link.SetWorkingDirectory(workingDir);
            }
            link.SetDescription(description);
            if (!string.IsNullOrEmpty(iconPath))
            {
                link.SetIconLocation(iconPath, 0);
            }

            var file = (IPersistFile)link;
            file.Save(shortcutPath, fRemember: false);
        }
        finally
        {
            Marshal.ReleaseComObject(link);
        }
    }
}
