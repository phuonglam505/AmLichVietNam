using System.IO;
using System.Windows.Media;
using WpfApplication = System.Windows.Application;

namespace AmLichDesktop.Services;

/// <summary>
/// Plays real, studio-quality royalty-free holiday audio tracks embedded as WPF resources
/// via native Windows MediaPlayer (supports MP3 &amp; WAV natively with ~0% CPU overhead):
/// - Fireworks (Tết &amp; 30/4): Real New Year's Eve fireworks recording (Wikimedia Commons)
/// - Mid-Autumn: Real East Asian flute &amp; guzheng instrumental "Eastern Thought" (Kevin MacLeod, CC-BY)
/// - Christmas: Real studio "Jingle Bells" chimes &amp; orchestra (Kevin MacLeod, CC-BY)
/// </summary>
public sealed class CelebrationAudioService : IDisposable
{
    private MediaPlayer? _player;
    private bool _disposed;
    private bool _isPlaying;

    public bool IsPlaying => _isPlaying;

    public static string? GetAssetFileName(DesktopCelebrationMode mode) => mode switch
    {
        DesktopCelebrationMode.TetFireworks => "fireworks.wav",
        DesktopCelebrationMode.Reunification30AprilFireworks => "fireworks.wav",
        DesktopCelebrationMode.MidAutumnMoonLanterns => "midautumn.mp3",
        DesktopCelebrationMode.ChristmasSnowfall => "christmas.mp3",
        _ => null
    };

    public static string? GetResourcePackUri(DesktopCelebrationMode mode)
    {
        string? file = GetAssetFileName(mode);
        return file is null ? null : $"pack://application:,,,/Assets/Audio/{file}";
    }

    public void StartAsync(DesktopCelebrationMode mode, double volume = 0.65)
    {
        if (_disposed || mode == DesktopCelebrationMode.None) return;

        string? filePath = EnsureExtractedAudioFile(mode);
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return;

        Stop();

        try
        {
            var player = new MediaPlayer();
            player.MediaEnded += (_, _) =>
            {
                if (_disposed || !_isPlaying) return;
                try
                {
                    player.Position = TimeSpan.Zero;
                    player.Play();
                }
                catch { }
            };
            player.Open(new Uri(filePath, UriKind.Absolute));
            player.Volume = Math.Clamp(volume, 0.05, 1.0);
            player.Play();
            _player = player;
            _isPlaying = true;
        }
        catch
        {
            Stop();
        }
    }

    public void SetVolume(double volume)
    {
        if (_player is not null)
        {
            try { _player.Volume = Math.Clamp(volume, 0.05, 1.0); } catch { }
        }
    }

    public void Stop()
    {
        _isPlaying = false;
        if (_player is not null)
        {
            var p = _player;
            _player = null;
            try { p.Stop(); } catch { }
            try { p.Close(); } catch { }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
    }

    private static string? EnsureExtractedAudioFile(DesktopCelebrationMode mode)
    {
        string? fileName = GetAssetFileName(mode);
        string? packUri = GetResourcePackUri(mode);
        if (fileName is null || packUri is null) return null;

        try
        {
            string cacheDir = Path.Combine(Path.GetTempPath(), "AmLichDesktop", "AudioCache");
            Directory.CreateDirectory(cacheDir);
            string targetPath = Path.Combine(cacheDir, fileName);

            var sri = WpfApplication.GetResourceStream(new Uri(packUri, UriKind.Absolute));
            if (sri?.Stream is null) return null;

            using var resStream = sri.Stream;
            if (File.Exists(targetPath) && new FileInfo(targetPath).Length == resStream.Length)
            {
                return targetPath;
            }

            using var fs = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.Read);
            resStream.CopyTo(fs);
            return targetPath;
        }
        catch
        {
            return null;
        }
    }
}
