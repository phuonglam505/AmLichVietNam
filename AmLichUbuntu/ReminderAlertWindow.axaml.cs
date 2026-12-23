using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using AmLichDesktop.Models;

namespace AmLichUbuntu;

public partial class ReminderAlertWindow : Window
{
    private readonly Action? _onComplete;
    private readonly Action<int>? _onSnoozeMinutes;
    private readonly ReminderAlertPosition _positionMode;
    private bool _allowClose;

    public ReminderAlertWindow()
    {
        InitializeComponent();
    }

    public ReminderAlertWindow(
        IReadOnlyList<ReminderItem> reminders,
        DateTime solarDate,
        LunarDate lunarDate,
        ReminderAlertPosition positionMode,
        Action? onComplete = null,
        Action<int>? onSnoozeMinutes = null)
    {
        InitializeComponent();
        _onComplete = onComplete;
        _onSnoozeMinutes = onSnoozeMinutes;
        _positionMode = positionMode;

        AlertDateText.Text = $"{solarDate:dd/MM/yyyy}";
        AlertLunarText.Text = $"Âm lịch: {lunarDate.Day}/{lunarDate.MonthName} {lunarDate.YearCanChi}";

        foreach (var rem in reminders)
        {
            var stack = new StackPanel { Spacing = 2 };
            stack.Children.Add(new TextBlock
            {
                Text = rem.Title,
                FontSize = 13,
                FontWeight = FontWeight.Bold,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap
            });
            stack.Children.Add(new TextBlock
            {
                Text = rem.MetaDisplay,
                FontSize = 10.5,
                Foreground = new SolidColorBrush(Color.Parse("#FFFDE68A"))
            });
            AlertItemsPanel.Children.Add(stack);
        }

        CompleteBtn.IsVisible = _onComplete is not null;
        SnoozePanel.IsVisible = _onSnoozeMinutes is not null;

        Closing += (_, e) =>
        {
            if (!_allowClose) e.Cancel = true;
        };

        Opened += (_, _) => PositionAlert();
    }

    private void PositionAlert()
    {
        var target = ComputeTargetPosition();
        if (!target.HasValue) return;

        ApplyExactPosition(target.Value);

        // GNOME Mutter (Ubuntu 24/26 XWayland) may shift newly mapped windows after SizeToContent;
        // re-confirm exact top-center (below top clock bar) or center-screen coordinates.
        DispatcherTimer.RunOnce(() =>
        {
            if (!IsVisible) return;
            var refreshed = ComputeTargetPosition();
            if (refreshed.HasValue && Position != refreshed.Value)
                Position = refreshed.Value;
        }, TimeSpan.FromMilliseconds(120));

        DispatcherTimer.RunOnce(() =>
        {
            if (!IsVisible) return;
            var refreshed = ComputeTargetPosition();
            if (refreshed.HasValue && Position != refreshed.Value)
                Position = refreshed.Value;
        }, TimeSpan.FromMilliseconds(280));
    }

    private PixelPoint? ComputeTargetPosition()
    {
        var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
        if (screen is null) return null;

        var wa = screen.WorkingArea;
        var bounds = screen.Bounds;
        double scale = screen.Scaling > 0 ? screen.Scaling : 1.0;
        int w = (int)Math.Round((Bounds.Width > 0 ? Bounds.Width : 404) * scale);
        int h = (int)Math.Round((Bounds.Height > 0 ? Bounds.Height : 185) * scale);

        int centerX = wa.X + Math.Max(0, (wa.Width - w) / 2);

        if (_positionMode == ReminderAlertPosition.BottomRightCorner)
        {
            // Ubuntu GNOME clock & date bar sits at the TOP CENTER of the screen.
            // Position the reminder directly beneath the top date/time bar (horizontally centered).
            int topY = wa.Y > bounds.Y
                ? wa.Y + (int)Math.Round(10 * scale)
                : bounds.Y + (int)Math.Round(42 * scale);
            return new PixelPoint(centerX, topY);
        }

        int centerY = wa.Y + Math.Max(0, (wa.Height - h) / 2);
        return new PixelPoint(centerX, centerY);
    }

    private void ApplyExactPosition(PixelPoint target)
    {
        if (Position == target)
            Position = new PixelPoint(target.X + 1, target.Y);
        Position = target;
    }

    public void ForceClose()
    {
        _allowClose = true;
        Close();
    }

    private void Snooze5_Click(object? sender, RoutedEventArgs e)
    {
        _onSnoozeMinutes?.Invoke(5);
        _allowClose = true;
        Close();
    }

    private void Snooze15_Click(object? sender, RoutedEventArgs e)
    {
        _onSnoozeMinutes?.Invoke(15);
        _allowClose = true;
        Close();
    }

    private void Complete_Click(object? sender, RoutedEventArgs e)
    {
        _onComplete?.Invoke();
        _allowClose = true;
        Close();
    }

    private void Dismiss_Click(object? sender, RoutedEventArgs e)
    {
        _allowClose = true;
        Close();
    }
}
