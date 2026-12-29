using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace AmLichDesktop.Services;

public static class Win32Helper
{
    private const int GwlExStyle = -20;
    private const int GwlHwndParent = -8;
    private const int WsExTopMost = 0x00000008;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExAppWindow = 0x00040000;
    private const int WsExTransparent = 0x00000020;
    private const int WsExNoActivate = 0x08000000;
    private const uint GwHwndNext = 2;
    private const uint GwHwndPrev = 3;

    public const int WmWindowPosChanging = 0x0046;
    public const int WmSettingChange = 0x001A;
    public const int WmSysCommand = 0x0112;
    public const int ScMinimize = 0xF020;
    public const int SpiSetDeskWallpaper = 0x0014;
    public const uint EventSystemForeground = 0x0003;
    public const uint WinEventOutOfContext = 0x0000;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const int SwRestore = 9;

    private static readonly IntPtr HwndTop = IntPtr.Zero;
    private static readonly IntPtr HwndBottom = new(1);
    private static readonly IntPtr HwndNoTopMost = new(-2);
    private static readonly IntPtr HwndTopMost = new(-1);

    public static bool IsWindows11 => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);
    public static int WindowsBuildNumber => Environment.OSVersion.Version.Build;

    public delegate void WinEventDelegate(
        IntPtr hWinEventHook,
        uint eventType,
        IntPtr hwnd,
        int idObject,
        int idChild,
        uint dwEventThread,
        uint dwmsEventTime);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern IntPtr SetWinEventHook(
        uint eventMin,
        uint eventMax,
        IntPtr hmodWinEventProc,
        WinEventDelegate lpfnWinEventProc,
        uint idProcess,
        uint idThread,
        uint dwFlags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnhookWinEvent(IntPtr hWinEventHook);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern IntPtr GetParent(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    private static IntPtr GetWindowLongPtrCompat(IntPtr hWnd, int nIndex)
    {
        return IntPtr.Size == 8
            ? GetWindowLongPtr64(hWnd, nIndex)
            : new IntPtr(GetWindowLong32(hWnd, nIndex));
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? lpClassName, string? lpWindowName);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr parentHandle, IntPtr childAfter, string? className, string? windowTitle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    private static IntPtr SetWindowLongPtrCompat(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
    {
        return IntPtr.Size == 8
            ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong)
            : new IntPtr(SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32()));
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct WindowPos
    {
        public IntPtr Hwnd;
        public IntPtr HwndInsertAfter;
        public int X;
        public int Y;
        public int Cx;
        public int Cy;
        public uint Flags;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int x,
        int y,
        int cx,
        int cy,
        uint uFlags);

    // --- Windows 11 Frosted Acrylic Blur & DWM Corner Rounding ---
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpDoNotRound = 1;
    private const int DwmwcpRound = 2;
    private const int DwmwcpRoundSmall = 3;

    private const int WcaAccentPolicy = 19;
    private const int AccentDisabled = 0;
    private const int AccentEnableAcrylicBlurBehind = 4;

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public int AccentState;
        public int AccentFlags;
        public uint GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public int Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nWidthEllipse, int nHeightEllipse);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, [MarshalAs(UnmanagedType.Bool)] bool bRedraw);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize);

    /// <summary>
    /// Compacts the managed GC heap (including LOH) and trims unused startup/JIT pages
    /// from the Windows working set so the desktop widget stays ultra-lightweight in RAM.
    /// </summary>
    public static void TrimWorkingSet()
    {
        try
        {
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode =
                System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            SetProcessWorkingSetSize(GetCurrentProcess(), new IntPtr(-1), new IntPtr(-1));
        }
        catch
        {
            // Safe no-op if trimming fails
        }
    }

    /// <summary>
    /// Enables or disables real-time Windows 11 Frosted Acrylic blur behind the widget,
    /// using theme-matched ABGR tint and a DPI-scaled rounded Win32 clip region so the
    /// frosted blur follows the exact rounded frame corners with zero square artifacts.
    /// </summary>
    public static void SetAcrylicBlurBehind(
        Window window,
        bool enable,
        double cornerRadiusDip = 12,
        System.Windows.Media.Color? tintColor = null)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        try
        {
            if (IsWindows11)
            {
                int cornerPref = enable
                    ? (cornerRadiusDip <= 6 ? DwmwcpRoundSmall : DwmwcpRound)
                    : DwmwcpDoNotRound;
                DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref cornerPref, sizeof(int));
            }

            uint abgrTint = 0u;
            if (enable)
            {
                var c = tintColor ?? System.Windows.Media.Color.FromArgb(42, 18, 26, 36);
                abgrTint = ((uint)c.A << 24) | ((uint)c.B << 16) | ((uint)c.G << 8) | c.R;
            }

            var accent = new AccentPolicy
            {
                AccentState = enable ? AccentEnableAcrylicBlurBehind : AccentDisabled,
                AccentFlags = enable ? 2 : 0,
                GradientColor = abgrTint
            };

            int size = Marshal.SizeOf<AccentPolicy>();
            IntPtr ptr = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(accent, ptr, false);
                var data = new WindowCompositionAttributeData
                {
                    Attribute = WcaAccentPolicy,
                    SizeOfData = size,
                    Data = ptr
                };
                SetWindowCompositionAttribute(hwnd, ref data);
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }

            UpdateAcrylicRoundRegion(window, enable, cornerRadiusDip);
        }
        catch
        {
            // Gracefully ignore on unsupported Windows builds
        }
    }

    public static void UpdateAcrylicRoundRegion(Window window, bool enable, double cornerRadiusDip)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        if (!enable)
        {
            SetWindowRgn(hwnd, IntPtr.Zero, bRedraw: true);
            return;
        }

        double wDip = window.ActualWidth > 0 ? window.ActualWidth : window.Width;
        double hDip = window.ActualHeight;
        if (wDip <= 0 || hDip <= 0) return;

        double dpiX = 1.0, dpiY = 1.0;
        var source = PresentationSource.FromVisual(window);
        if (source?.CompositionTarget is not null)
        {
            dpiX = source.CompositionTarget.TransformToDevice.M11;
            dpiY = source.CompositionTarget.TransformToDevice.M22;
        }

        int wPx = Math.Max(1, (int)Math.Round(wDip * dpiX));
        int hPx = Math.Max(1, (int)Math.Round(hDip * dpiY));
        int ellipseX = Math.Max(0, (int)Math.Round(cornerRadiusDip * 2.0 * dpiX));
        int ellipseY = Math.Max(0, (int)Math.Round(cornerRadiusDip * 2.0 * dpiY));

        IntPtr hRgn = CreateRoundRectRgn(0, 0, wPx + 1, hPx + 1, ellipseX, ellipseY);
        if (hRgn != IntPtr.Zero)
        {
            if (SetWindowRgn(hwnd, hRgn, bRedraw: true) == 0)
            {
                DeleteObject(hRgn);
            }
        }
    }

    public static void HideFromAltTab(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        int exStyle = GetWindowLong(hwnd, GwlExStyle);
        exStyle |= WsExToolWindow;
        exStyle &= ~WsExAppWindow;
        SetWindowLong(hwnd, GwlExStyle, exStyle);
    }

    /// <summary>
    /// Makes a full-screen celebration overlay 100% click-through and non-focus-stealing
    /// so the user can interact with desktop icons and apps seamlessly behind fireworks/lanterns.
    /// </summary>
    public static void MakeClickThroughOverlay(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        int exStyle = GetWindowLong(hwnd, GwlExStyle);
        exStyle |= WsExToolWindow | WsExTransparent | WsExNoActivate;
        exStyle &= ~WsExAppWindow;
        SetWindowLong(hwnd, GwlExStyle, exStyle);
    }

    /// <summary>
    /// Locates the Windows 11 desktop shell host window (Progman or WorkerW hosting SHELLDLL_DefView).
    /// Setting it as the window Owner (GWLP_HWNDPARENT) keeps WPF transparency and drag-and-drop working
    /// while preventing Win+D (Show Desktop) from hiding the widget.
    /// </summary>
    public static IntPtr GetDesktopShellOwnerHandle()
    {
        IntPtr progman = FindWindow("Progman", null);
        if (progman != IntPtr.Zero)
        {
            IntPtr defView = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (defView != IntPtr.Zero)
            {
                return progman;
            }
        }

        IntPtr workerHost = IntPtr.Zero;
        EnumWindows((topHandle, _) =>
        {
            IntPtr defView = FindWindowEx(topHandle, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (defView != IntPtr.Zero)
            {
                workerHost = topHandle;
                return false;
            }
            return true;
        }, IntPtr.Zero);

        return workerHost != IntPtr.Zero ? workerHost : progman;
    }

    public static string GetWindowClassName(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return string.Empty;
        var sb = new StringBuilder(64);
        int len = GetClassName(hwnd, sb, sb.Capacity);
        return len > 0 ? sb.ToString() : string.Empty;
    }

    /// <summary>
    /// Detects whether the given HWND is the Windows Desktop shell window raised by Win+D
    /// (Progman, WorkerW hosting SHELLDLL_DefView, SHELLDLL_DefView, or desktop SysListView32).
    /// </summary>
    public static bool IsDesktopShellWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return false;

        IntPtr cur = hwnd;
        for (int depth = 0; depth < 4 && cur != IntPtr.Zero; depth++)
        {
            string cls = GetWindowClassName(cur);
            if (cls.Equals("SHELLDLL_DefView", StringComparison.Ordinal))
            {
                return true;
            }
            if (cls.Equals("Progman", StringComparison.Ordinal) ||
                cls.Equals("WorkerW", StringComparison.Ordinal))
            {
                if (FindWindowEx(cur, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
                {
                    return true;
                }
            }
            cur = GetParent(cur);
        }

        return false;
    }

    public static bool IsDesktopCurrentlyForeground() => IsDesktopShellWindow(GetForegroundWindow());

    public static void SetWin11DesktopWidgetPinning(Window window, bool enable)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        if (enable)
        {
            IntPtr desktopOwner = GetDesktopShellOwnerHandle();
            if (desktopOwner != IntPtr.Zero && GetWindowLongPtrCompat(hwnd, GwlHwndParent) != desktopOwner)
            {
                SetWindowLongPtrCompat(hwnd, GwlHwndParent, desktopOwner);
            }

            PlaceDirectlyAboveDesktop(window, desktopOwner);
        }
        else
        {
            if (GetWindowLongPtrCompat(hwnd, GwlHwndParent) != IntPtr.Zero)
            {
                SetWindowLongPtrCompat(hwnd, GwlHwndParent, IntPtr.Zero);
            }
        }
    }

    private static bool IsTopMostWindow(IntPtr hwnd) =>
        hwnd != IntPtr.Zero && (GetWindowLong(hwnd, GwlExStyle) & WsExTopMost) != 0;

    /// <summary>
    /// Computes the exact Win32 hWndInsertAfter anchor that places <paramref name="myHwnd"/>
    /// strictly BELOW every normal application window and strictly ABOVE the desktop shell
    /// (<paramref name="desktopOwner"/> hosting wallpaper/icons).
    /// Returns IntPtr.Zero when <paramref name="myHwnd"/> is ALREADY in that exact slot.
    /// </summary>
    private static IntPtr ResolveDesktopAnchorInsertAfter(IntPtr myHwnd, IntPtr desktopOwner, out bool alreadyAnchored)
    {
        alreadyAnchored = false;
        if (desktopOwner == IntPtr.Zero)
        {
            return HwndBottom;
        }

        // Walk upward from desktopOwner skipping invisible helper windows (e.g. Default IME / MSCTFIME UI)
        // to find the first VISIBLE window above the desktop shell.
        IntPtr cur = GetWindow(desktopOwner, GwHwndPrev);
        IntPtr firstNonSelf = IntPtr.Zero;
        int guard = 0;
        while (cur != IntPtr.Zero && guard++ < 64)
        {
            if (cur == myHwnd)
            {
                // No visible window sits between myHwnd and desktopOwner -> already anchored right above desktop!
                alreadyAnchored = true;
                return IntPtr.Zero;
            }

            if (IsWindowVisible(cur))
            {
                firstNonSelf = cur;
                break;
            }

            cur = GetWindow(cur, GwHwndPrev);
        }

        // If no visible non-TopMost window sits above desktopOwner (genuine Win+D Show Desktop),
        // HWND_NOTOPMOST places our widget immediately above desktopOwner & below the Taskbar.
        if (firstNonSelf == IntPtr.Zero || IsTopMostWindow(firstNonSelf))
        {
            return HwndNoTopMost;
        }

        // Normal state (other visible apps are open above desktopOwner): place our widget directly AFTER
        // the lowest visible app, which puts it strictly BELOW every open app and strictly ABOVE desktopOwner!
        return firstNonSelf;
    }

    /// <summary>
    /// Anchors the desktop widget directly above the Windows desktop shell (WorkerW/Progman)
    /// and strictly beneath every other normal application window — NEVER using HWND_TOP.
    /// Works seamlessly both during normal work (under all apps) and during Win+D (visible above raised WorkerW).
    /// </summary>
    public static void PlaceDirectlyAboveDesktop(Window window, IntPtr? cachedDesktopOwner = null)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        IntPtr desktopOwner = cachedDesktopOwner ?? GetDesktopShellOwnerHandle();
        if (desktopOwner != IntPtr.Zero && GetWindowLongPtrCompat(hwnd, GwlHwndParent) != desktopOwner)
        {
            SetWindowLongPtrCompat(hwnd, GwlHwndParent, desktopOwner);
        }

        if (IsIconic(hwnd))
        {
            ShowWindow(hwnd, SwRestore);
        }

        IntPtr insertAfter = ResolveDesktopAnchorInsertAfter(hwnd, desktopOwner, out bool alreadyAnchored);
        if (alreadyAnchored)
        {
            return;
        }

        SetWindowPos(hwnd, insertAfter, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
    }

    /// <summary>
    /// Checks whether any other visible non-TopMost application window currently sits below <paramref name="myHwnd"/>
    /// (above the desktop shell). Used in non-pinned DesktopBottom mode to avoid unnecessary Z-order churn.
    /// </summary>
    private static bool HasVisibleAppBelow(IntPtr myHwnd, IntPtr desktopOwner)
    {
        IntPtr cur = GetWindow(myHwnd, GwHwndNext);
        int guard = 0;
        while (cur != IntPtr.Zero && cur != desktopOwner && guard++ < 256)
        {
            if (IsWindowVisible(cur) && !IsDesktopShellWindow(cur))
            {
                string cls = GetWindowClassName(cur);
                if (!cls.Equals("Progman", StringComparison.Ordinal) &&
                    !cls.Equals("WorkerW", StringComparison.Ordinal))
                {
                    return true;
                }
            }
            cur = GetWindow(cur, GwHwndNext);
        }
        return false;
    }

    public static void SendToDesktopBottom(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        // If pinned to desktopOwner, always keep it anchored right above the live desktopOwner (below all open apps).
        IntPtr owner = GetWindowLongPtrCompat(hwnd, GwlHwndParent);
        if (owner != IntPtr.Zero)
        {
            PlaceDirectlyAboveDesktop(window);
            return;
        }

        SetWindowPos(hwnd, HwndBottom, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
    }

    public static void SetNormalZOrder(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        SetWindowPos(hwnd, HwndNoTopMost, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
    }

    public static void SetTopMostZOrder(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        SetWindowPos(hwnd, HwndTopMost, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
    }

    /// <summary>
    /// Keeps the desktop widget strictly beneath all other applications during clicks, activations,
    /// and resizes: if already anchored directly above the desktop shell, asserts SWP_NOZORDER
    /// (zero flicker); if anything pushed it above another app, smoothly redirects hWndInsertAfter
    /// straight back underneath all open apps in the same WM_WINDOWPOSCHANGING pass.
    /// </summary>
    public static void ForceBottomInWindowPosChanging(IntPtr hwnd, IntPtr lParam, bool isDesktopPinned)
    {
        var pos = Marshal.PtrToStructure<WindowPos>(lParam);
        if ((pos.Flags & SwpNoZOrder) != 0)
        {
            return;
        }

        if (isDesktopPinned)
        {
            IntPtr desktopOwner = GetWindowLongPtrCompat(hwnd, GwlHwndParent);
            if (desktopOwner == IntPtr.Zero || !IsDesktopShellWindow(desktopOwner))
            {
                desktopOwner = GetDesktopShellOwnerHandle();
            }

            IntPtr insertAfter = ResolveDesktopAnchorInsertAfter(hwnd, desktopOwner, out bool alreadyAnchored);
            if (alreadyAnchored)
            {
                pos.Flags |= SwpNoZOrder;
            }
            else
            {
                pos.HwndInsertAfter = insertAfter;
            }
            Marshal.StructureToPtr(pos, lParam, fDeleteOld: true);
            return;
        }

        // Classic DesktopBottom (unpinned): keep below all other visible apps without flicker.
        if (pos.HwndInsertAfter == HwndBottom)
        {
            return;
        }

        IntPtr shellOwner = GetDesktopShellOwnerHandle();
        if (!HasVisibleAppBelow(hwnd, shellOwner))
        {
            pos.Flags |= SwpNoZOrder;
        }
        else
        {
            pos.HwndInsertAfter = HwndBottom;
        }
        Marshal.StructureToPtr(pos, lParam, fDeleteOld: true);
    }

    public static Rect GetWorkAreaDip(Window window, Forms.Screen screen)
    {
        Matrix transform = Matrix.Identity;
        var source = PresentationSource.FromVisual(window);
        if (source?.CompositionTarget is not null)
        {
            transform = source.CompositionTarget.TransformFromDevice;
        }

        var wa = screen.WorkingArea;
        var topLeft = transform.Transform(new System.Windows.Point(wa.Left, wa.Top));
        var bottomRight = transform.Transform(new System.Windows.Point(wa.Right, wa.Bottom));
        return new Rect(topLeft, bottomRight);
    }

    public static Rect GetBoundsDip(Window window, Forms.Screen screen)
    {
        Matrix transform = Matrix.Identity;
        var source = PresentationSource.FromVisual(window);
        if (source?.CompositionTarget is not null)
        {
            transform = source.CompositionTarget.TransformFromDevice;
        }

        var b = screen.Bounds;
        var topLeft = transform.Transform(new System.Windows.Point(b.Left, b.Top));
        var bottomRight = transform.Transform(new System.Windows.Point(b.Right, b.Bottom));
        return new Rect(topLeft, bottomRight);
    }

    public static System.Windows.Point GetDefaultTopRightPosition(Window window, double widgetWidth, double margin = 22)
    {
        var primary = Forms.Screen.PrimaryScreen;
        if (primary is null)
        {
            return new System.Windows.Point(
                Math.Max(margin, SystemParameters.WorkArea.Right - widgetWidth - margin),
                SystemParameters.WorkArea.Top + margin);
        }

        Rect wa = GetWorkAreaDip(window, primary);
        return new System.Windows.Point(Math.Max(wa.Left + margin, wa.Right - widgetWidth - margin), wa.Top + margin);
    }

    public static bool IsPositionVisibleOnAnyScreen(Window window, double left, double top, double width, double height)
    {
        var rect = new Rect(left, top, Math.Max(width, 100), Math.Max(height, 100));
        foreach (var screen in Forms.Screen.AllScreens)
        {
            Rect wa = GetWorkAreaDip(window, screen);
            var intersection = Rect.Intersect(rect, wa);
            if (!intersection.IsEmpty && intersection.Width >= 60 && intersection.Height >= 60)
            {
                return true;
            }
        }
        return false;
    }

    public static (double Left, double Top) SnapToNearestScreenEdge(
        Window window,
        double left,
        double top,
        double width,
        double height,
        double snapThreshold = 16,
        double edgePadding = 8)
    {
        double centerX = left + width / 2.0;
        double centerY = top + height / 2.0;

        Forms.Screen? nearestScreen = null;
        double bestDist = double.MaxValue;
        Rect nearestWorkArea = SystemParameters.WorkArea;

        foreach (var screen in Forms.Screen.AllScreens)
        {
            Rect wa = GetWorkAreaDip(window, screen);
            double clampedX = Math.Clamp(centerX, wa.Left, wa.Right);
            double clampedY = Math.Clamp(centerY, wa.Top, wa.Bottom);
            double dx = centerX - clampedX;
            double dy = centerY - clampedY;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist < bestDist)
            {
                bestDist = dist;
                nearestScreen = screen;
                nearestWorkArea = wa;
            }
        }

        if (nearestScreen is null)
        {
            return (left, top);
        }

        double newLeft = left;
        double newTop = top;

        if (Math.Abs(left - (nearestWorkArea.Left + edgePadding)) <= snapThreshold)
            newLeft = nearestWorkArea.Left + edgePadding;
        else if (Math.Abs((left + width) - (nearestWorkArea.Right - edgePadding)) <= snapThreshold)
            newLeft = nearestWorkArea.Right - width - edgePadding;

        if (Math.Abs(top - (nearestWorkArea.Top + edgePadding)) <= snapThreshold)
            newTop = nearestWorkArea.Top + edgePadding;
        else if (Math.Abs((top + height) - (nearestWorkArea.Bottom - edgePadding)) <= snapThreshold)
            newTop = nearestWorkArea.Bottom - height - edgePadding;

        // Keep at least partially inside the nearest monitor work area
        newLeft = Math.Clamp(newLeft, nearestWorkArea.Left - width + 80, nearestWorkArea.Right - 80);
        newTop = Math.Clamp(newTop, nearestWorkArea.Top, nearestWorkArea.Bottom - 60);

        return (newLeft, newTop);
    }

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int pquns);

    private const int QunsBusy = 2;
    private const int QunsRunningD3dFullScreen = 3;
    private const int QunsPresentationMode = 4;

    /// <summary>
    /// Detects whether another app is currently running fullscreen (game, video, PowerPoint presentation)
    /// so automatic holiday desktop celebrations pause respectfully without interrupting the user.
    /// </summary>
    public static bool IsOtherAppFullscreen()
    {
        try
        {
            if (SHQueryUserNotificationState(out int state) == 0)
            {
                return state is QunsBusy or QunsRunningD3dFullScreen or QunsPresentationMode;
            }
        }
        catch
        {
            // Ignore on restricted environments
        }
        return false;
    }
}
