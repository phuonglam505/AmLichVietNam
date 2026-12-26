using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using AmLichDesktop.Services;

namespace AmLichUbuntu;

public partial class UpdatePromptWindow : Window
{
    private readonly AppUpdateInfo _update;
    private readonly Action<string> _onSkipVersion;
    private CancellationTokenSource? _downloadCts;
    private bool _isDownloading;

    public UpdatePromptWindow()
    {
        _update = null!;
        _onSkipVersion = _ => { };
        InitializeComponent();
    }

    public UpdatePromptWindow(AppUpdateInfo update, Action<string> onSkipVersion)
    {
        _update = update;
        _onSkipVersion = onSkipVersion;
        InitializeComponent();

        VersionSummaryText.Text = $"{UpdateService.GetCurrentVersionDisplay()}  →  {update.TagName}";
        ReleaseTitleText.Text = string.IsNullOrWhiteSpace(update.Title)
            ? $"Phiên bản {update.TagName} đã sẵn sàng"
            : update.Title;

        if (update.IsStoreManaged)
        {
            AssetSizeText.Text = "Ubuntu Snap Store";
            UpdateNowBtn.Content = "Mở trang phát hành";
        }
        else if (update.RecommendedAsset is not null && update.RecommendedAsset.SizeBytes > 0)
        {
            double mb = update.RecommendedAsset.SizeBytes / (1024.0 * 1024.0);
            AssetSizeText.Text = $"{mb:0.0} MB (.deb)";
        }
        else
        {
            UpdateNowBtn.Content = "Mở trang tải về";
        }

        ReleaseNotesText.Text = string.IsNullOrWhiteSpace(update.ReleaseNotes)
            ? "Cải tiến hiệu năng, độ ổn định và bổ sung tính năng mới."
            : update.ReleaseNotes;

        KeyDown += (_, e) => { if (e.Key == Key.Escape && !_isDownloading) Close(); };
        Closed += (_, _) =>
        {
            _downloadCts?.Cancel();
            _downloadCts?.Dispose();
        };
    }

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }

    private async void UpdateNow_Click(object? sender, RoutedEventArgs e)
    {
        if (_isDownloading) return;

        if (_update.IsStoreManaged || _update.RecommendedAsset is null)
        {
            UpdateService.OpenUrl(_update.HtmlUrl);
            Close();
            return;
        }

        _isDownloading = true;
        UpdateNowBtn.IsEnabled = false;
        SkipBtn.IsEnabled = false;
        LaterBtn.Content = "Hủy";
        ErrorStatusText.IsVisible = false;
        ProgressPanel.IsVisible = true;
        DownloadProgressBar.IsIndeterminate = true;
        StatusText.Text = $"Đang tải {_update.RecommendedAsset.Name}...";
        ProgressPctText.Text = "...";

        _downloadCts = new CancellationTokenSource();
        var (ok, localDeb, msg) = await UpdateService.DownloadAssetAsync(_update.RecommendedAsset, progress: null, _downloadCts.Token);
        DownloadProgressBar.IsIndeterminate = false;

        if (!ok || string.IsNullOrWhiteSpace(localDeb))
        {
            _isDownloading = false;
            UpdateNowBtn.IsEnabled = true;
            SkipBtn.IsEnabled = true;
            LaterBtn.Content = "Để sau";
            ErrorStatusText.Text = msg;
            ErrorStatusText.IsVisible = true;
            return;
        }

        DownloadProgressBar.Value = 100;
        ProgressPctText.Text = "100%";
        StatusText.Text = "Đang cài đặt gói .deb (nhập mật khẩu Ubuntu nếu được hỏi)...";

        var (launched, launchMsg) = UpdateService.LaunchUbuntuDebUpdateAndRestart(localDeb);
        if (!launched)
        {
            _isDownloading = false;
            UpdateNowBtn.IsEnabled = true;
            SkipBtn.IsEnabled = true;
            LaterBtn.Content = "Đóng";
            ErrorStatusText.Text = launchMsg;
            ErrorStatusText.IsVisible = true;
            return;
        }

        StatusText.Text = launchMsg;
        LaterBtn.Content = "Đóng";
    }

    private void SkipVersion_Click(object? sender, RoutedEventArgs e)
    {
        _onSkipVersion(_update.TagName);
        Close();
    }

    private void Later_Click(object? sender, RoutedEventArgs e)
    {
        _downloadCts?.Cancel();
        Close();
    }
}
