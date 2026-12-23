using System.Diagnostics;
using System.Globalization;
using System.IO;
using Avalonia.Platform;

namespace AmLichUbuntu.Services;

/// <summary>
/// Lightweight Linux audio player for Vietnamese holiday celebration soundtracks
/// (fireworks.wav, midautumn.mp3, christmas.mp3). Uses native Ubuntu audio tools
/// (pw-play / paplay / ffplay / mpv / mpg123 / aplay) with zero extra managed dependencies.
/// </summary>
public sealed class UbuntuCelebrationAudioService : IDisposable
{
    private readonly object _sync = new();
    private Process? _playerProcess;
    private bool _disposed;

    public void Start(UbuntuCelebrationMode mode, double volume = 0.65)
    {
        Stop();
        if (mode == UbuntuCelebrationMode.None || !OperatingSystem.IsLinux()) return;

        string? fileName = mode switch
        {
            UbuntuCelebrationMode.TetFireworks => "fireworks.wav",
            UbuntuCelebrationMode.Reunification30AprilFireworks => "fireworks.wav",
            UbuntuCelebrationMode.MidAutumnMoonLanterns => "midautumn.mp3",
            UbuntuCelebrationMode.ChristmasSnowfall => "christmas.mp3",
            _ => null
        };
        if (string.IsNullOrEmpty(fileName)) return;

        double clampedVol = Math.Clamp(volume, 0.05, 1.0);
        Task.Run(() =>
        {
            string? audioPath = EnsureExtractedAudioFile(fileName);
            if (string.IsNullOrEmpty(audioPath) || _disposed) return;

            bool isWav = fileName.EndsWith(".wav", StringComparison.OrdinalIgnoreCase);
            LaunchBestLinuxPlayer(audioPath, isWav, clampedVol);
        });
    }

    private void LaunchBestLinuxPlayer(string audioPath, bool isWav, double volume)
    {
        int pct = Math.Clamp((int)Math.Round(volume * 100), 5, 100);
        int paVol = Math.Clamp((int)Math.Round(volume * 65536), 3276, 65536);
        string pwVol = volume.ToString("0.00", CultureInfo.InvariantCulture);

        // PipeWire (pw-play) & PulseAudio (paplay) ship preinstalled on Ubuntu 24.04 / 26.04!
        // For MP3, ffplay / mpv / pw-play / mpg123 / gst-play-1.0 are tried in priority order.
        var candidates = isWav
            ? new (string Tool, string[] Args)[]
            {
                ("pw-play", ["--volume", pwVol, audioPath]),
                ("paplay", [$"--volume={paVol}", audioPath]),
                ("ffplay", ["-nodisp", "-autoexit", "-loglevel", "quiet", "-volume", pct.ToString(), audioPath]),
                ("mpv", ["--no-video", "--really-quiet", $"--volume={pct}", audioPath]),
                ("aplay", ["-q", audioPath])
            }
            : new (string Tool, string[] Args)[]
            {
                ("ffplay", ["-nodisp", "-autoexit", "-loglevel", "quiet", "-volume", pct.ToString(), audioPath]),
                ("mpv", ["--no-video", "--really-quiet", $"--volume={pct}", audioPath]),
                ("pw-play", ["--volume", pwVol, audioPath]),
                ("paplay", [$"--volume={paVol}", audioPath]),
                ("mpg123", ["-q", audioPath]),
                ("gst-play-1.0", ["--no-interactive", "--quiet", $"--volume={pwVol}", audioPath])
            };

        foreach (var (tool, args) in candidates)
        {
            string? resolved = FindLinuxExecutable(tool);
            if (resolved is null) continue;

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = resolved,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                foreach (string a in args) psi.ArgumentList.Add(a);

                lock (_sync)
                {
                    if (_disposed) return;
                    _playerProcess = Process.Start(psi);
                }

                if (_playerProcess is not null)
                {
                    // Brief probe: if tool rejects format immediately (e.g. paplay without mp3 codec), fall through
                    if (_playerProcess.WaitForExit(180) && _playerProcess.ExitCode != 0)
                    {
                        lock (_sync)
                        {
                            try { _playerProcess?.Dispose(); } catch { }
                            _playerProcess = null;
                        }
                        continue;
                    }
                    return;
                }
            }
            catch
            {
                // Try next player candidate
            }
        }
    }

    private static string? FindLinuxExecutable(string name)
    {
        string[] dirs = ["/usr/bin", "/bin", "/usr/local/bin", "/snap/bin"];
        foreach (string d in dirs)
        {
            string full = Path.Combine(d, name);
            if (File.Exists(full)) return full;
        }
        return null;
    }

    private static string? EnsureExtractedAudioFile(string fileName)
    {
        try
        {
            string baseDir = Environment.GetEnvironmentVariable("SNAP_USER_COMMON")
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache", "AmLichDesktop");
            string audioDir = Path.Combine(baseDir, "audio");
            Directory.CreateDirectory(audioDir);

            string target = Path.Combine(audioDir, fileName);
            if (File.Exists(target) && new FileInfo(target).Length > 1024)
                return target;

            var uri = new Uri($"avares://AmLichUbuntu/Assets/Audio/{fileName}");
            if (!AssetLoader.Exists(uri)) return null;

            using var src = AssetLoader.Open(uri);
            using var dst = File.Create(target);
            src.CopyTo(dst);
            return target;
        }
        catch
        {
            return null;
        }
    }

    public void Stop()
    {
        lock (_sync)
        {
            if (_playerProcess is null) return;
            try
            {
                if (!_playerProcess.HasExited)
                    _playerProcess.Kill(entireProcessTree: true);
            }
            catch { }
            try { _playerProcess.Dispose(); } catch { }
            _playerProcess = null;
        }
    }

    public void Dispose()
    {
        _disposed = true;
        Stop();
    }
}
