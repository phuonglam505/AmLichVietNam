using System.Windows;
using System.Windows.Input;
using AmLichDesktop.Services;

namespace AmLichDesktop;

public partial class UpdatePromptWindow : Window
{
    private readonly AppUpdateInfo _update;
    private readonly Action<string> _onSkipVersion;
    private readonly Action _onRequestRestartExit;
    private CancellationTokenSource? _downloadCts;
    private bool _isDownloading;

    public UpdatePromptWindow(
        AppUpdateInfo update,
        Action<string> onSkipVersion,
        Action onRequestRestartExit)
    {
        _update = update;
        _onSkipVersion = onSkipVersion;
        _onRequestRestartExit = onRequestRestartExit;

        InitializeComponent();

        VersionSummaryText.Text = $"{UpdateService.GetCurrentVersionDisplay()}  →  {update.TagName}";
        ReleaseTitleText.Text = string.IsNullOrWhiteSpace(update.Title)
            ? $"Phiên bản {update.TagName} đã sẵn sàng"
            : update.Title;

        if (update.IsStoreManaged)
        {
            AssetSizeText.Text = "Microsoft Store";
            UpdateNowBtn.Content = "Mở Microsoft Store";
        }
        else if (update.RecommendedAsset is not null && update.RecommendedAsset.SizeBytes > 0)
        {
            double mb = update.RecommendedAsset.SizeBytes / (1024.0 * 1024.0);
            AssetSizeText.Text = $"{mb:0.0} MB";
        }
        else
        {
            UpdateNowBtn.Content = "Mở trang tải về";
        }

        ReleaseNotesText.Text = string.IsNullOrWhiteSpace(update.ReleaseNotes)
            ? "Cải tiến hiệu năng, độ ổn định và bổ sung tính năng mới."
            : update.ReleaseNotes;

        Closed += (_, _) =>
        {
            _downloadCts?.Cancel();
            _downloadCts?.Dispose();
        };
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            try { DragMove(); } catch { }
        }
    }

    private async void UpdateNow_Click(object sender, RoutedEventArgs e)
    {
        if (_isDownloading) return;

        // Microsoft Store (MSIX): redirect to Store app update page
        if (_update.IsStoreManaged)
        {
            UpdateService.OpenUrl(_update.StoreDeepLink ?? "ms-windows-store://downloadsandupdates");
            Close();
            return;
        }

        if (_update.RecommendedAsset is null)
        {
            UpdateService.OpenUrl(_update.HtmlUrl);
            Close();
            return;
        }

        _isDownloading = true;
        UpdateNowBtn.IsEnabled = false;
        SkipBtn.IsEnabled = false;
        LaterBtn.Content = "Hủy";
        ErrorStatusText.Visibility = Visibility.Collapsed;
        ProgressPanel.Visibility = Visibility.Visible;
        StatusText.Text = $"Đang tải {_update.RecommendedAsset.Name}...";
        DownloadProgressBar.Value = 0;
        ProgressPctText.Text = "0%";

        _downloadCts = new CancellationTokenSource();
        var progress = new Progress<double>(ratio =>
        {
            double pct = Math.Clamp(ratio * 100.0, 0, 100);
            DownloadProgressBar.Value = pct;
            ProgressPctText.Text = $"{pct:0}%";
        });

        var (ok, localPath, msg) = await UpdateService.DownloadAssetAsync(_update.RecommendedAsset, progress, _downloadCts.Token);
        if (!ok || string.IsNullOrWhiteSpace(localPath))
        {
            _isDownloading = false;
            UpdateNowBtn.IsEnabled = true;
            SkipBtn.IsEnabled = true;
            LaterBtn.Content = "Để sau";
            ErrorStatusText.Text = msg;
            ErrorStatusText.Visibility = Visibility.Visible;
            return;
        }

        StatusText.Text = "Đang cài đặt và khởi động lại...";
        ProgressPctText.Text = "100%";
        DownloadProgressBar.Value = 100;

        var (launched, launchMsg) = UpdateService.LaunchWindowsSelfReplaceAndRestart(localPath);
        if (!launched)
        {
            _isDownloading = false;
            UpdateNowBtn.IsEnabled = true;
            SkipBtn.IsEnabled = true;
            LaterBtn.Content = "Đóng";
            ErrorStatusText.Text = launchMsg;
            ErrorStatusText.Visibility = Visibility.Visible;
            return;
        }

        Close();
        _onRequestRestartExit();
    }

    private void SkipVersion_Click(object sender, RoutedEventArgs e)
    {
        _onSkipVersion(_update.TagName);
        Close();
    }

    private void Later_Click(object sender, RoutedEventArgs e)
    {
        _downloadCts?.Cancel();
        Close();
    }
}
