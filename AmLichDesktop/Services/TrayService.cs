using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using AmLichDesktop.Models;
using Forms = System.Windows.Forms;

namespace AmLichDesktop.Services;

public sealed class TrayService : IDisposable
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Forms.ToolStripMenuItem _showHideItem;
    private readonly Forms.ToolStripMenuItem _lockItem;
    private readonly Forms.ToolStripMenuItem _win11WidgetItem;
    private readonly Forms.ToolStripMenuItem _dndItem;
    private readonly Forms.ToolStripMenuItem _startupItem;
    private readonly Dictionary<WidgetDisplayMode, Forms.ToolStripMenuItem> _displayModeItems = new();
    private readonly Dictionary<WidgetLayerMode, Forms.ToolStripMenuItem> _layerItems = new();
    private readonly Dictionary<WidgetTheme, Forms.ToolStripMenuItem> _themeItems = new();
    private Icon? _currentIcon;

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr handle);

    public event Action? ToggleVisibilityRequested;
    public event Action? OpenSettingsRequested;
    public event Action? OpenDateLookupRequested;
    public event Action? JumpToTodayRequested;
    public event Action<WidgetDisplayMode>? DisplayModeRequested;
    public event Action? ToggleLockRequested;
    public event Action? ToggleWin11WidgetOnlyRequested;
    public event Action? ToggleDoNotDisturbRequested;
    public event Action<WidgetLayerMode>? LayerModeRequested;
    public event Action<WidgetTheme>? ThemeRequested;
    public event Action<double>? OpacityRequested;
    public event Action? ToggleStartupRequested;
    public event Action? CreateDesktopShortcutRequested;
    public event Action? CheckForUpdatesRequested;
    public event Action<DesktopCelebrationMode>? TriggerCelebrationRequested;
    public event Action? StopCelebrationRequested;
    public event Action? ResetPositionRequested;
    public event Action? ExitRequested;

    public TrayService()
    {
        var menu = new Forms.ContextMenuStrip();

        _showHideItem = new Forms.ToolStripMenuItem("Ẩn / Hiện lịch trên Desktop", null, (_, _) => ToggleVisibilityRequested?.Invoke());
        var settingsItem = new Forms.ToolStripMenuItem("Cài đặt...", null, (_, _) => OpenSettingsRequested?.Invoke());
        var lookupItem = new Forms.ToolStripMenuItem("Tra cứu Âm ↔ Dương & Đếm ngược Tết...", null, (_, _) => OpenDateLookupRequested?.Invoke());
        var todayItem = new Forms.ToolStripMenuItem("Về ngày hôm nay", null, (_, _) => JumpToTodayRequested?.Invoke());

        var displayModeMenu = new Forms.ToolStripMenuItem("Kiểu lịch");
        AddDisplayModeOption(displayModeMenu, "Gọn (Ngày, Giờ & Nhắc việc)", WidgetDisplayMode.ClockAndReminders);
        AddDisplayModeOption(displayModeMenu, "Hoàng đạo (Mệnh ngày, Giờ hoàng đạo & Tuổi xung)", WidgetDisplayMode.AuspiciousInfo);
        AddDisplayModeOption(displayModeMenu, "Thời tiết (Ngày, Giờ, Thời tiết & Nhắc việc)", WidgetDisplayMode.ClockRemindersAndWeather);
        AddDisplayModeOption(displayModeMenu, "Đầy đủ (Tất cả + Lịch tháng)", WidgetDisplayMode.FullCalendar);

        _lockItem = new Forms.ToolStripMenuItem("Khóa vị trí kéo thả", null, (_, _) => ToggleLockRequested?.Invoke());
        _win11WidgetItem = new Forms.ToolStripMenuItem("Ghim trên Desktop (giữ khi Win+D)", null, (_, _) => ToggleWin11WidgetOnlyRequested?.Invoke());
        _dndItem = new Forms.ToolStripMenuItem("Không làm phiền (tắt hiệu ứng & âm thanh)", null, (_, _) => ToggleDoNotDisturbRequested?.Invoke());

        var layerMenu = new Forms.ToolStripMenuItem("Lớp hiển thị");
        AddLayerOption(layerMenu, "Ghim trên Desktop (mặc định)", WidgetLayerMode.DesktopBottom);
        AddLayerOption(layerMenu, "Cửa sổ bình thường", WidgetLayerMode.Normal);
        AddLayerOption(layerMenu, "Luôn trên cùng", WidgetLayerMode.AlwaysOnTop);

        var themeMenu = new Forms.ToolStripMenuItem("Giao diện màu sắc");
        AddThemeOption(themeMenu, "Lịch Vạn Niên (Xanh lá - mặc định)", WidgetTheme.VanNienGreen);
        AddThemeOption(themeMenu, "Kính tối (Dark Glass)", WidgetTheme.DarkGlass);
        AddThemeOption(themeMenu, "Giấy sáng Đỏ", WidgetTheme.LightPaper);
        AddThemeOption(themeMenu, "Đỏ Vàng Truyền thống", WidgetTheme.TraditionalRed);
        AddThemeOption(themeMenu, "Ngọc Bích (Jade Night)", WidgetTheme.JadeNight);
        AddThemeOption(themeMenu, "Sơn Mài Vàng (Lacquer Gold)", WidgetTheme.LacquerGold);
        AddThemeOption(themeMenu, "Sương Mai (Misty Sky)", WidgetTheme.MistySky);

        var opacityMenu = new Forms.ToolStripMenuItem("Độ trong suốt");
        foreach (int percent in new[] { 100, 95, 85, 75, 65, 50 })
        {
            double value = percent / 100.0;
            opacityMenu.DropDownItems.Add(new Forms.ToolStripMenuItem($"{percent}%", null, (_, _) => OpacityRequested?.Invoke(value)));
        }

        var celebrationMenu = new Forms.ToolStripMenuItem("Hiệu ứng lễ hội (Toàn màn hình)");
        celebrationMenu.DropDownItems.Add(new Forms.ToolStripMenuItem("🎆 Bắn pháo hoa Tết Nguyên Đán", null, (_, _) => TriggerCelebrationRequested?.Invoke(DesktopCelebrationMode.TetFireworks)));
        celebrationMenu.DropDownItems.Add(new Forms.ToolStripMenuItem("🎆 Bắn pháo hoa mừng 30/4", null, (_, _) => TriggerCelebrationRequested?.Invoke(DesktopCelebrationMode.Reunification30AprilFireworks)));
        celebrationMenu.DropDownItems.Add(new Forms.ToolStripMenuItem("🏮 Đêm Rằm Trung Thu (Trăng & Đèn lồng)", null, (_, _) => TriggerCelebrationRequested?.Invoke(DesktopCelebrationMode.MidAutumnMoonLanterns)));
        celebrationMenu.DropDownItems.Add(new Forms.ToolStripMenuItem("❄️ Đêm Giáng Sinh (Tuyết & Đèn Noel)", null, (_, _) => TriggerCelebrationRequested?.Invoke(DesktopCelebrationMode.ChristmasSnowfall)));
        celebrationMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
        celebrationMenu.DropDownItems.Add(new Forms.ToolStripMenuItem("✕ Tắt hiệu ứng đang chạy", null, (_, _) => StopCelebrationRequested?.Invoke()));

        _startupItem = new Forms.ToolStripMenuItem("Khởi động cùng Windows", null, (_, _) => ToggleStartupRequested?.Invoke());
        var shortcutItem = new Forms.ToolStripMenuItem("Tạo shortcut ngoài Desktop", null, (_, _) => CreateDesktopShortcutRequested?.Invoke());
        var checkUpdateItem = new Forms.ToolStripMenuItem("Kiểm tra cập nhật...", null, (_, _) => CheckForUpdatesRequested?.Invoke());
        var resetPosItem = new Forms.ToolStripMenuItem("Đặt lại vị trí mặc định", null, (_, _) => ResetPositionRequested?.Invoke());
        var exitItem = new Forms.ToolStripMenuItem("Thoát Âm Lịch Desktop", null, (_, _) => ExitRequested?.Invoke());

        menu.Items.Add(_showHideItem);
        menu.Items.Add(settingsItem);
        menu.Items.Add(lookupItem);
        menu.Items.Add(todayItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(displayModeMenu);
        menu.Items.Add(_lockItem);
        menu.Items.Add(_win11WidgetItem);
        menu.Items.Add(layerMenu);
        menu.Items.Add(themeMenu);
        menu.Items.Add(opacityMenu);
        menu.Items.Add(celebrationMenu);
        menu.Items.Add(_dndItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(_startupItem);
        menu.Items.Add(shortcutItem);
        menu.Items.Add(checkUpdateItem);
        menu.Items.Add(resetPosItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(exitItem);

        _notifyIcon = new Forms.NotifyIcon
        {
            ContextMenuStrip = menu,
            Visible = true,
            Text = "Âm Lịch Desktop"
        };

        _notifyIcon.DoubleClick += (_, _) => ToggleVisibilityRequested?.Invoke();
        UpdateCalendarIcon(DateTime.Today, LunarCalendarEngine.GetLunarDate(DateTime.Today));
    }

    private void AddDisplayModeOption(Forms.ToolStripMenuItem parent, string label, WidgetDisplayMode mode)
    {
        var item = new Forms.ToolStripMenuItem(label, null, (_, _) => DisplayModeRequested?.Invoke(mode));
        _displayModeItems[mode] = item;
        parent.DropDownItems.Add(item);
    }

    private void AddLayerOption(Forms.ToolStripMenuItem parent, string label, WidgetLayerMode mode)
    {
        var item = new Forms.ToolStripMenuItem(label, null, (_, _) => LayerModeRequested?.Invoke(mode));
        _layerItems[mode] = item;
        parent.DropDownItems.Add(item);
    }

    private void AddThemeOption(Forms.ToolStripMenuItem parent, string label, WidgetTheme theme)
    {
        var item = new Forms.ToolStripMenuItem(label, null, (_, _) => ThemeRequested?.Invoke(theme));
        _themeItems[theme] = item;
        parent.DropDownItems.Add(item);
    }

    public void SyncState(AppSettings settings, bool isVisible)
    {
        _showHideItem.Text = isVisible ? "Ẩn lịch trên Desktop" : "Hiện lịch trên Desktop";
        _lockItem.Checked = settings.IsPositionLocked;
        _win11WidgetItem.Checked = settings.Win11WidgetOnlyMode;
        _win11WidgetItem.Enabled = true;
        _dndItem.Checked = settings.DoNotDisturbMode;
        _startupItem.Checked = settings.StartWithWindows;

        foreach (var kvp in _displayModeItems)
            kvp.Value.Checked = kvp.Key == settings.DisplayMode;

        foreach (var kvp in _layerItems)
            kvp.Value.Checked = kvp.Key == settings.LayerMode;

        foreach (var kvp in _themeItems)
            kvp.Value.Checked = kvp.Key == settings.Theme;
    }

    public void ShowReminderNotification(string title, string message)
    {
        _notifyIcon.BalloonTipIcon = Forms.ToolTipIcon.Info;
        _notifyIcon.BalloonTipTitle = title;
        _notifyIcon.BalloonTipText = message;
        _notifyIcon.ShowBalloonTip(7000);
    }

    public void UpdateCalendarIcon(DateTime today, LunarDate lunar)
    {
        string shortWeekday = today.DayOfWeek switch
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

        string lunarMonthText = lunar.IsLeapMonth ? $"{lunar.Month}N" : lunar.Month.ToString();
        string tooltip = $"Âm lịch: {lunar.Day}/{lunarMonthText} {lunar.YearCanChi}\nDương lịch: {shortWeekday}, {today:dd/MM/yyyy}";
        _notifyIcon.Text = tooltip.Length > 63 ? tooltip[..63] : tooltip;

        Icon newIcon = CreateLunarDayIcon(lunar.Day);
        _notifyIcon.Icon = newIcon;

        if (_currentIcon is not null)
        {
            IntPtr oldHandle = _currentIcon.Handle;
            _currentIcon.Dispose();
            DestroyIcon(oldHandle);
        }
        _currentIcon = newIcon;
    }

    private static Icon CreateLunarDayIcon(int lunarDay)
    {
        // Render at 64x64 with fixed 96 DPI and GraphicsUnit.Pixel so high-DPI Windows machines
        // (125% / 150% / 175% / 200% scaling) NEVER oversize the font or clip 2-digit days like "14" into "1"!
        using var bmp = new Bitmap(64, 64, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        bmp.SetResolution(96f, 96f);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.Clear(Color.Transparent);

        // Vietnamese lacquer crimson & antique-gold rounded calendar badge
        using var bgPath = CreateRoundedRect(new Rectangle(2, 2, 58, 58), 14);
        using var bgBrush = new LinearGradientBrush(
            new Rectangle(2, 2, 60, 60),
            Color.FromArgb(255, 200, 30, 30),
            Color.FromArgb(255, 127, 29, 29),
            LinearGradientMode.Vertical);
        using var headerBrush = new SolidBrush(Color.FromArgb(255, 245, 158, 11));
        using var borderPen = new Pen(Color.FromArgb(255, 253, 224, 71), 3.0f);

        g.FillPath(bgBrush, bgPath);
        g.SetClip(bgPath);
        g.FillRectangle(headerBrush, 2, 2, 60, 14);
        g.ResetClip();
        g.DrawPath(borderPen, bgPath);

        string text = lunarDay.ToString();
        bool isSpecial = lunarDay == 1 || lunarDay == 15;

        using var sf = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip
        };

        float fontSizePx = text.Length > 1 ? 35f : 39f;
        Font font = new("Segoe UI", fontSizePx, FontStyle.Bold, GraphicsUnit.Pixel);
        SizeF measured = g.MeasureString(text, font, 100, sf);
        const float maxTextWidth = 48f;
        if (measured.Width > maxTextWidth && measured.Width > 0)
        {
            font.Dispose();
            fontSizePx = Math.Max(22f, fontSizePx * (maxTextWidth / measured.Width));
            font = new Font("Segoe UI", fontSizePx, FontStyle.Bold, GraphicsUnit.Pixel);
        }

        using (font)
        using (var shadowBrush = new SolidBrush(Color.FromArgb(145, 0, 0, 0)))
        using (var textBrush = new SolidBrush(isSpecial ? Color.FromArgb(255, 254, 240, 138) : Color.White))
        {
            var textRect = new RectangleF(2, 16, 58, 44);
            var shadowRect = new RectangleF(4, 18, 58, 44);
            g.DrawString(text, font, shadowBrush, shadowRect, sf);
            g.DrawString(text, font, textBrush, textRect, sf);
        }

        IntPtr hIcon = bmp.GetHicon();
        return Icon.FromHandle(hIcon);
    }

    private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        if (_currentIcon is not null)
        {
            IntPtr oldHandle = _currentIcon.Handle;
            _currentIcon.Dispose();
            DestroyIcon(oldHandle);
            _currentIcon = null;
        }
    }
}
