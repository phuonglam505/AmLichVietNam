using System.IO;
using Avalonia;

namespace AmLichUbuntu;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex) WriteCrashLog("AppDomain", ex);
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            WriteCrashLog("TaskScheduler", e.Exception);
            e.SetObserved();
        };

        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            WriteCrashLog("Main", ex);
            throw;
        }
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .With(new X11PlatformOptions
            {
                // Pure CPU Skia Software rendering avoids EGL/GLX/Mesa black-window crashes
                // on Ubuntu 24.04 XWayland, VirtualBox, VMware, and mixed GPU drivers while
                // keeping transparent rounded corners razor-sharp.
                RenderingMode = [X11RenderingMode.Software],
                EnableMultiTouch = false
            })
            .WithInterFont()
            .LogToTrace();

    public static void WriteCrashLog(string source, Exception ex)
    {
        try
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string dir = Path.Combine(home, ".config", "AmLichDesktop");
            Directory.CreateDirectory(dir);
            File.AppendAllText(
                Path.Combine(dir, "ubuntu-error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ({source})\n{ex}\n\n");
        }
        catch { }
    }
}
