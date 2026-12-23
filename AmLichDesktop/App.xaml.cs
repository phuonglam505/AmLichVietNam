using System.Threading;
using System.Windows;
using WpfApplication = System.Windows.Application;
using WpfMessageBox = System.Windows.MessageBox;

namespace AmLichDesktop;

public partial class App : WpfApplication
{
    private const string SingleInstanceMutexName = "Global\\AmLichDesktop_Widget_SingleInstance";
    private const string ShowWidgetEventName = "Local\\AmLichDesktop_ShowWidget_Signal";

    private Mutex? _singleInstanceMutex;
    private EventWaitHandle? _showSignalEvent;
    private CancellationTokenSource? _signalCts;
    private MainWindow? _mainWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            WpfMessageBox.Show(
                $"Đã xảy ra lỗi không mong muốn: {args.Exception.Message}",
                "Âm Lịch Desktop",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            args.Handled = true;
        };

        bool requireWin11Arg = e.Args.Any(a =>
            a.Equals("--win11-widget", StringComparison.OrdinalIgnoreCase) ||
            a.Equals("--widget-only", StringComparison.OrdinalIgnoreCase));

        if (requireWin11Arg && !Services.Win32Helper.IsWindows11)
        {
            WpfMessageBox.Show(
                "Tham số --win11-widget yêu cầu hệ điều hành Windows 11 (Build 22000 trở lên).\nTrên Windows 10, hãy mở trực tiếp AmLichDesktop.exe (không kèm tham số).",
                "Âm Lịch Desktop",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            Shutdown();
            return;
        }

        _singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool isNewInstance);
        if (!isNewInstance)
        {
            // Signal the running instance to immediately show & focus the widget (great when hidden in System Tray!)
            try
            {
                if (EventWaitHandle.TryOpenExisting(ShowWidgetEventName, out var existingSignal))
                {
                    using (existingSignal)
                    {
                        existingSignal.Set();
                    }
                    Shutdown();
                    return;
                }
            }
            catch
            {
                // Fall back to polite info message if IPC signal unavailable
            }

            WpfMessageBox.Show(
                "Âm Lịch Desktop đang chạy trên màn hình hoặc trong khay hệ thống (System Tray).",
                "Âm Lịch Desktop",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown();
            return;
        }

        StartShowSignalListener();

        _mainWindow = new MainWindow();
        MainWindow = _mainWindow;
        _mainWindow.Show();
    }

    private void StartShowSignalListener()
    {
        try
        {
            _showSignalEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowWidgetEventName);
            _signalCts = new CancellationTokenSource();
            var ct = _signalCts.Token;

            var listenerThread = new Thread(() =>
            {
                WaitHandle[] handles = [_showSignalEvent, ct.WaitHandle];
                while (!ct.IsCancellationRequested)
                {
                    int idx = WaitHandle.WaitAny(handles);
                    if (idx == 0 && !ct.IsCancellationRequested)
                    {
                        Dispatcher.BeginInvoke(() => _mainWindow?.BringWidgetToFrontFromExternalLaunch());
                    }
                }
            })
            {
                IsBackground = true,
                Name = "AmLichShowSignalListener"
            };
            listenerThread.Start();
        }
        catch
        {
            // Non-critical if IPC event creation fails
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _signalCts?.Cancel(); } catch { }
        _signalCts?.Dispose();
        _showSignalEvent?.Dispose();
        try { _singleInstanceMutex?.ReleaseMutex(); } catch { }
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
