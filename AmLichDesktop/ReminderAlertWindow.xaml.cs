using System.Media;
using System.Windows;
using System.Windows.Input;
using AmLichDesktop.Models;
using AmLichDesktop.Services;
using Forms = System.Windows.Forms;

namespace AmLichDesktop;

public partial class ReminderAlertWindow : Window
{
    private readonly ReminderAlertPosition _positionMode;
    private readonly Action? _onCompleteClicked;
    private readonly Action<int>? _onSnoozeMinutes;
    private readonly bool _muteSound;
    private bool _allowClose;

    public ReminderAlertWindow(
        IReadOnlyList<ReminderItem> reminders,
        DateTime solarDate,
        LunarDate lunarDate,
        ReminderAlertPosition positionMode,
        Action? onCompleteClicked = null,
        bool isPreview = false,
        Action<int>? onSnoozeMinutes = null,
        bool muteSound = false)
    {
        InitializeComponent();

        _positionMode = positionMode;
        _onCompleteClicked = onCompleteClicked;
        _onSnoozeMinutes = onSnoozeMinutes;
        _muteSound = muteSound;

        ConfigureContent(reminders, solarDate, lunarDate, isPreview);
        ConfigureLayoutForMode();

        SourceInitialized += (_, _) =>
        {
            Win32Helper.HideFromAltTab(this);
            Win32Helper.SetTopMostZOrder(this);
        };
        Loaded += (_, _) =>
        {
            PositionWindow();
            Win32Helper.SetTopMostZOrder(this);
            if (!_muteSound)
            {
                try { SystemSounds.Exclamation.Play(); } catch { }
            }
        };
        Deactivated += (_, _) =>
        {
            // Keep firmly above all other apps until dismissed via "Bỏ qua"
            if (!_allowClose && IsLoaded)
            {
                Topmost = true;
                Win32Helper.SetTopMostZOrder(this);
            }
        };
        Closing += (_, e) =>
        {
            if (!_allowClose)
            {
                e.Cancel = true;
            }
        };
    }

    private void ConfigureContent(
        IReadOnlyList<ReminderItem> reminders,
        DateTime solarDate,
        LunarDate lunarDate,
        bool isPreview)
    {
        AlertHeaderLabel.Text = isPreview
            ? "XEM THỬ NHẮC VIỆC"
            : "NHẮC VIỆC ĐẾN GIỜ";

        var first = reminders[0];
        AlertTitleText.Text = first.Title;

        AlertTimeBadge.Text = !string.IsNullOrWhiteSpace(first.RemindTime)
            ? first.RemindTime
            : DateTime.Now.ToString("HH:mm");

        if (isPreview || _onSnoozeMinutes is null)
        {
            Snooze5Button.Visibility = Visibility.Collapsed;
            Snooze15Button.Visibility = Visibility.Collapsed;
        }

        if (reminders.Count > 1)
        {
            AlertExtraItemsText.Visibility = Visibility.Visible;
            AlertExtraItemsText.Text = string.Join(
                Environment.NewLine,
                reminders.Skip(1).Select(r =>
                    string.IsNullOrWhiteSpace(r.RemindTime) ? $"• {r.Title}" : $"• [{r.RemindTime}] {r.Title}"));
        }

        string weekday = LunarCalendarEngine.GetVietnameseDayOfWeek(solarDate.DayOfWeek);
        AlertDateInfoText.Text = $"{weekday}, {solarDate:dd/MM/yyyy} · {lunarDate.FullDisplay}";

        if (!isPreview && _onCompleteClicked is not null &&
            reminders.Count == 1 && first.Recurrence == ReminderRecurrence.None)
        {
            CompleteButton.Visibility = Visibility.Visible;
        }
    }

    private void ConfigureLayoutForMode()
    {
        if (_positionMode == ReminderAlertPosition.BottomRightCorner)
        {
            Width = 368;
            AlertTitleText.FontSize = 16.5;
            AlertTitleText.TextAlignment = TextAlignment.Left;
            AlertExtraItemsText.TextAlignment = TextAlignment.Left;
            AlertDateInfoText.TextAlignment = TextAlignment.Left;
            AlertBodyPanel.Margin = new Thickness(14, 12, 14, 12);
        }
        else
        {
            Width = 468;
            AlertTitleText.FontSize = 22;
            AlertTitleText.TextAlignment = TextAlignment.Center;
            AlertExtraItemsText.TextAlignment = TextAlignment.Center;
            AlertDateInfoText.TextAlignment = TextAlignment.Center;
            AlertBodyPanel.Margin = new Thickness(20, 18, 20, 18);
        }
    }

    private void PositionWindow()
    {
        UpdateLayout();
        double w = ActualWidth > 0 ? ActualWidth : Width;
        double h = ActualHeight > 0 ? ActualHeight : 230;

        Rect wa = SystemParameters.WorkArea;
        if (Forms.Screen.PrimaryScreen is not null)
        {
            wa = Win32Helper.GetWorkAreaDip(this, Forms.Screen.PrimaryScreen);
        }

        if (_positionMode == ReminderAlertPosition.BottomRightCorner)
        {
            // Right above the Windows taskbar clock in the bottom-right corner
            Left = Math.Max(wa.Left + 8, wa.Right - w - 4);
            Top = Math.Max(wa.Top + 8, wa.Bottom - h - 4);
        }
        else
        {
            // Dead center of the primary screen
            Left = wa.Left + (wa.Width - w) / 2.0;
            Top = wa.Top + (wa.Height - h) / 2.0;
        }
    }

    private void AlertCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.OriginalSource is not System.Windows.Controls.Primitives.ButtonBase)
        {
            try { DragMove(); } catch (InvalidOperationException) { }
        }
    }

    private void Snooze5Button_Click(object sender, RoutedEventArgs e)
    {
        _onSnoozeMinutes?.Invoke(5);
        ForceClose();
    }

    private void Snooze15Button_Click(object sender, RoutedEventArgs e)
    {
        _onSnoozeMinutes?.Invoke(15);
        ForceClose();
    }

    private void CompleteButton_Click(object sender, RoutedEventArgs e)
    {
        _onCompleteClicked?.Invoke();
        ForceClose();
    }

    private void DismissButton_Click(object sender, RoutedEventArgs e)
    {
        ForceClose();
    }

    public void ForceClose()
    {
        _allowClose = true;
        Close();
    }
}
