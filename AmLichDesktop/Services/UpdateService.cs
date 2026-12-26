using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace AmLichDesktop.Services;

public sealed record ReleaseAssetInfo(string Name, string DownloadUrl, long SizeBytes);

public sealed record AppUpdateInfo(
    Version LatestVersion,
    string TagName,
    string Title,
    string ReleaseNotes,
    string HtmlUrl,
    DateTimeOffset PublishedAt,
    ReleaseAssetInfo? RecommendedAsset,
    bool IsStoreManaged,
    string? StoreDeepLink);

/// <summary>
/// Cross-platform (Windows + Ubuntu Linux) automatic updater backed by GitHub Releases.
/// - On Linux: uses native curl/wget strictly (zero .NET HttpClient/OpenSSL usage for Ubuntu 26 safety).
/// - On Windows MSIX / Ubuntu Snap: respectfully directs updates to Microsoft Store / Snap instead of self-patching.
/// - On Windows Portable .exe: downloads verified PE binary and performs atomic swap + restart via temp script.
/// - On Ubuntu .deb: downloads verified Debian archive and installs cleanly via pkexec apt-get + restart.
/// </summary>
public static class UpdateService
{
    public const string GitHubOwner = "phuonglam505";
    public const string GitHubRepo = "AmLichVietNam";
    private const string LatestReleaseApiUrl = $"https://api.github.com/repos/{GitHubOwner}/{GitHubRepo}/releases/latest";
    private const string ReleasesPageUrl = $"https://github.com/{GitHubOwner}/{GitHubRepo}/releases/latest";

    private static readonly Lazy<HttpClient> LazyHttp = new(() =>
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("AmLichVietNam-Updater/2.5");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    });

    public static Version GetCurrentVersion()
    {
        var raw = Assembly.GetEntryAssembly()?.GetName().Version
            ?? Assembly.GetExecutingAssembly().GetName().Version
            ?? new Version(2, 5, 0);
        return NormalizeVersion(raw);
    }

    public static string GetCurrentVersionDisplay()
    {
        var v = GetCurrentVersion();
        return $"v{v.Major}.{v.Minor}.{v.Build}";
    }

    public static Version NormalizeVersion(Version v) =>
        new(Math.Max(0, v.Major), Math.Max(0, v.Minor), Math.Max(0, v.Build));

    public static bool TryParseVersionTag(string? tag, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(tag)) return false;

        string cleaned = tag.Trim();
        if (cleaned.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            cleaned = cleaned[1..];

        int dashIdx = cleaned.IndexOf('-');
        if (dashIdx > 0) cleaned = cleaned[..dashIdx];

        if (!Version.TryParse(cleaned, out var parsed)) return false;
        version = NormalizeVersion(parsed);
        return true;
    }

    public static bool IsNewerVersion(Version latest, Version current) =>
        NormalizeVersion(latest) > NormalizeVersion(current);

    public static bool IsRunningInLinuxSnap() =>
        OperatingSystem.IsLinux() && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SNAP"));

    public static bool IsRunningStandaloneWindowsExe()
    {
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            string? exe = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(exe) && File.Exists(exe))
            {
                return new FileInfo(exe).Length > 40L * 1024 * 1024;
            }
        }
        catch { }
        return false;
    }

    public static async Task<(bool Success, AppUpdateInfo? Update, string Message)> CheckForUpdateAsync(
        bool isWindowsMsix = false,
        string? msixPackageFamilyName = null,
        CancellationToken ct = default)
    {
        try
        {
            string? json = await FetchStringAsync(LatestReleaseApiUrl, ct);
            if (string.IsNullOrWhiteSpace(json))
            {
                return (false, null, "Không thể kết nối máy chủ GitHub để kiểm tra cập nhật.");
            }

            bool isLinux = OperatingSystem.IsLinux();
            bool preferStandalone = IsRunningStandaloneWindowsExe();
            var parsed = ParseGitHubReleaseJson(
                json,
                isLinux: isLinux,
                preferWindowsStandalone: preferStandalone,
                isStoreManaged: isWindowsMsix || IsRunningInLinuxSnap(),
                storeDeepLink: isWindowsMsix && !string.IsNullOrWhiteSpace(msixPackageFamilyName)
                    ? $"ms-windows-store://pdp/?PFN={msixPackageFamilyName}"
                    : null);

            if (parsed is null)
            {
                return (false, null, "Không đọc được thông tin phiên bản mới từ GitHub.");
            }

            Version current = GetCurrentVersion();
            if (!IsNewerVersion(parsed.LatestVersion, current))
            {
                return (true, null, $"Bạn đang dùng phiên bản mới nhất ({GetCurrentVersionDisplay()}).");
            }

            return (true, parsed, $"Đã có phiên bản mới {parsed.TagName}!");
        }
        catch (OperationCanceledException)
        {
            return (false, null, "Đã hủy kiểm tra cập nhật.");
        }
        catch (Exception ex)
        {
            return (false, null, $"Lỗi kiểm tra cập nhật: {ex.Message}");
        }
    }

    public static AppUpdateInfo? ParseGitHubReleaseJson(
        string json,
        bool isLinux,
        bool preferWindowsStandalone,
        bool isStoreManaged = false,
        string? storeDeepLink = null)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        string tagName = root.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString() ?? string.Empty : string.Empty;
        if (!TryParseVersionTag(tagName, out Version latestVer)) return null;

        string title = root.TryGetProperty("name", out var nameEl) ? nameEl.GetString() ?? tagName : tagName;
        string body = root.TryGetProperty("body", out var bodyEl) ? bodyEl.GetString() ?? string.Empty : string.Empty;
        string htmlUrl = root.TryGetProperty("html_url", out var urlEl) ? urlEl.GetString() ?? ReleasesPageUrl : ReleasesPageUrl;
        DateTimeOffset publishedAt = DateTimeOffset.UtcNow;
        if (root.TryGetProperty("published_at", out var pubEl) &&
            DateTimeOffset.TryParse(pubEl.GetString(), out var parsedDate))
        {
            publishedAt = parsedDate;
        }

        var assets = new List<ReleaseAssetInfo>();
        if (root.TryGetProperty("assets", out var assetsEl) && assetsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var a in assetsEl.EnumerateArray())
            {
                string aName = a.TryGetProperty("name", out var an) ? an.GetString() ?? string.Empty : string.Empty;
                string aUrl = a.TryGetProperty("browser_download_url", out var au) ? au.GetString() ?? string.Empty : string.Empty;
                long aSize = a.TryGetProperty("size", out var asz) && asz.TryGetInt64(out long sz) ? sz : 0;
                if (!string.IsNullOrWhiteSpace(aName) && !string.IsNullOrWhiteSpace(aUrl))
                {
                    assets.Add(new ReleaseAssetInfo(aName, aUrl, aSize));
                }
            }
        }

        ReleaseAssetInfo? best = SelectBestAsset(assets, isLinux, preferWindowsStandalone);
        return new AppUpdateInfo(latestVer, tagName, title, body.Trim(), htmlUrl, publishedAt, best, isStoreManaged, storeDeepLink);
    }

    public static ReleaseAssetInfo? SelectBestAsset(
        IReadOnlyList<ReleaseAssetInfo> assets,
        bool isLinux,
        bool preferWindowsStandalone)
    {
        if (assets.Count == 0) return null;

        if (isLinux)
        {
            return assets.FirstOrDefault(a => a.Name.EndsWith(".deb", StringComparison.OrdinalIgnoreCase) &&
                                              a.Name.Contains("amd64", StringComparison.OrdinalIgnoreCase))
                ?? assets.FirstOrDefault(a => a.Name.EndsWith(".deb", StringComparison.OrdinalIgnoreCase));
        }

        var exeAssets = assets.Where(a => a.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)).ToList();
        if (exeAssets.Count == 0) return null;
        if (exeAssets.Count == 1) return exeAssets[0];

        if (preferWindowsStandalone)
        {
            return exeAssets.FirstOrDefault(a => a.Name.Contains("Standalone", StringComparison.OrdinalIgnoreCase))
                ?? exeAssets.OrderByDescending(a => a.SizeBytes).First();
        }

        return exeAssets.FirstOrDefault(a => !a.Name.Contains("Standalone", StringComparison.OrdinalIgnoreCase))
            ?? exeAssets.OrderBy(a => a.SizeBytes).First();
    }

    public static bool IsValidDownloadedBinary(string filePath, bool expectDebianArchive)
    {
        try
        {
            var fi = new FileInfo(filePath);
            if (!fi.Exists || fi.Length < 1024 * 512) return false;

            byte[] header = new byte[8];
            using var fs = File.OpenRead(filePath);
            int read = fs.Read(header, 0, header.Length);
            if (read < 8) return false;

            if (expectDebianArchive)
            {
                // Debian .deb files are standard ar archives starting with "!<arch>\n"
                return Encoding.ASCII.GetString(header, 0, 8) == "!<arch>\n";
            }

            // Windows PE executables always start with "MZ"
            return header[0] == (byte)'M' && header[1] == (byte)'Z';
        }
        catch
        {
            return false;
        }
    }

    public static async Task<(bool Success, string? LocalPath, string Message)> DownloadAssetAsync(
        ReleaseAssetInfo asset,
        IProgress<double>? progress = null,
        CancellationToken ct = default)
    {
        bool isDeb = asset.Name.EndsWith(".deb", StringComparison.OrdinalIgnoreCase);
        string safeName = $"AmLichUpdate_{Guid.NewGuid():N}_{(isDeb ? "pkg.deb" : "app.exe")}";
        string tempPath = Path.Combine(Path.GetTempPath(), safeName);

        try
        {
            if (OperatingSystem.IsLinux())
            {
                progress?.Report(0.15);
                bool ok = await DownloadViaLinuxNativeToolAsync(asset.DownloadUrl, tempPath, ct);
                if (!ok)
                {
                    TryDelete(tempPath);
                    return (false, null, "Không thể tải gói cập nhật bằng curl/wget.");
                }
                progress?.Report(1.0);
            }
            else
            {
                using var resp = await LazyHttp.Value.GetAsync(asset.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
                resp.EnsureSuccessStatusCode();
                long total = resp.Content.Headers.ContentLength ?? asset.SizeBytes;

                await using var netStream = await resp.Content.ReadAsStreamAsync(ct);
                await using var fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536, true);

                byte[] buffer = new byte[65536];
                long downloaded = 0;
                int bytesRead;
                while ((bytesRead = await netStream.ReadAsync(buffer, ct)) > 0)
                {
                    await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
                    downloaded += bytesRead;
                    if (total > 0)
                    {
                        progress?.Report(Math.Clamp((double)downloaded / total, 0.0, 1.0));
                    }
                }
            }

            if (!IsValidDownloadedBinary(tempPath, expectDebianArchive: isDeb))
            {
                TryDelete(tempPath);
                return (false, null, "File tải về không hợp lệ hoặc bị gián đoạn. Vui lòng thử lại.");
            }

            return (true, tempPath, "Tải xuống hoàn tất.");
        }
        catch (OperationCanceledException)
        {
            TryDelete(tempPath);
            return (false, null, "Đã hủy tải xuống.");
        }
        catch (Exception ex)
        {
            TryDelete(tempPath);
            return (false, null, $"Lỗi tải bản cập nhật: {ex.Message}");
        }
    }

    /// <summary>
    /// Stages an atomic Windows self-update script that waits for the current process to exit,
    /// replaces the running .exe safely, and launches the new version automatically.
    /// </summary>
    public static (bool Success, string Message) LaunchWindowsSelfReplaceAndRestart(string downloadedExePath)
    {
        if (!OperatingSystem.IsWindows()) return (false, "Chỉ hỗ trợ trên Windows.");

        string? currentExe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(currentExe) || !File.Exists(currentExe))
            return (false, "Không xác định được đường dẫn file ứng dụng hiện tại.");

        // Check if current app directory is writable; if not (e.g. Program Files), fall back to ShellExecute installer/folder
        string? appDir = Path.GetDirectoryName(currentExe);
        if (string.IsNullOrWhiteSpace(appDir) || !CanWriteToDirectory(appDir))
        {
            OpenUrl(Path.GetDirectoryName(downloadedExePath) ?? ReleasesPageUrl);
            return (false, "Thư mục cài đặt chỉ đọc — đã mở thư mục chứa bản mới để bạn chép đè thủ công.");
        }

        try
        {
            int pid = Environment.ProcessId;
            string scriptPath = Path.Combine(Path.GetTempPath(), $"amlich_update_{pid}.ps1");
            string escapedNew = downloadedExePath.Replace("'", "''");
            string escapedTarget = currentExe.Replace("'", "''");

            string psScript =
                $"$pidToWait = {pid}\r\n" +
                $"for ($i = 0; $i -lt 40; $i++) {{ if (-not (Get-Process -Id $pidToWait -ErrorAction SilentlyContinue)) {{ break }}; Start-Sleep -Milliseconds 250 }}\r\n" +
                $"$src = '{escapedNew}'\r\n" +
                $"$dst = '{escapedTarget}'\r\n" +
                $"for ($t = 0; $t -lt 10; $t++) {{\r\n" +
                $"  try {{ Copy-Item -LiteralPath $src -Destination $dst -Force; break }}\r\n" +
                $"  catch {{ Start-Sleep -Milliseconds 400 }}\r\n" +
                $"}}\r\n" +
                $"Remove-Item -LiteralPath $src -Force -ErrorAction SilentlyContinue\r\n" +
                $"Start-Process -FilePath $dst\r\n" +
                $"Remove-Item -LiteralPath $MyInvocation.MyCommand.Path -Force -ErrorAction SilentlyContinue\r\n";

            File.WriteAllText(scriptPath, psScript, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{scriptPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            });

            return (true, "Đang cài đặt bản mới và khởi động lại...");
        }
        catch (Exception ex)
        {
            return (false, $"Không thể khởi chạy bộ cập nhật: {ex.Message}");
        }
    }

    /// <summary>
    /// Installs a downloaded .deb on Ubuntu using GUI Polkit elevation (pkexec apt-get install --reinstall)
    /// and restarts /usr/bin/amlich-vietnam automatically.
    /// </summary>
    public static (bool Success, string Message) LaunchUbuntuDebUpdateAndRestart(string downloadedDebPath)
    {
        if (!OperatingSystem.IsLinux()) return (false, "Chỉ hỗ trợ trên Ubuntu Linux.");

        try
        {
            string scriptPath = $"/tmp/amlich_ubuntu_update_{Environment.ProcessId}.sh";
            string safeDeb = downloadedDebPath.Replace("'", "'\\''");
            string script =
                "#!/bin/sh\n" +
                $"DEB='{safeDeb}'\n" +
                "if command -v pkexec >/dev/null 2>&1; then\n" +
                "  pkexec apt-get install -y --reinstall \"$DEB\" >/tmp/amlich-update.log 2>&1\n" +
                "  RC=$?\n" +
                "  rm -f \"$DEB\"\n" +
                "  if [ $RC -eq 0 ]; then\n" +
                "    pkill -f AmLichUbuntu 2>/dev/null || true\n" +
                "    sleep 1\n" +
                "    nohup /usr/bin/amlich-vietnam >/dev/null 2>&1 &\n" +
                "  fi\n" +
                "fi\n" +
                "rm -f \"$0\"\n";

            File.WriteAllText(scriptPath, script, new UTF8Encoding(false));
            Process.Start(new ProcessStartInfo("chmod", $"+x \"{scriptPath}\"") { UseShellExecute = false })?.WaitForExit(1500);

            Process.Start(new ProcessStartInfo
            {
                FileName = "/bin/sh",
                Arguments = $"\"{scriptPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            });

            return (true, "Vui lòng nhập mật khẩu Ubuntu ở hộp thoại xác nhận để hoàn tất cập nhật!");
        }
        catch (Exception ex)
        {
            return (false, $"Không thể khởi chạy cập nhật .deb: {ex.Message}");
        }
    }

    public static void OpenUrl(string url)
    {
        try
        {
            if (OperatingSystem.IsLinux())
            {
                Process.Start(new ProcessStartInfo("xdg-open", url) { UseShellExecute = false });
            }
            else
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
        }
        catch { }
    }

    private static bool CanWriteToDirectory(string dir)
    {
        try
        {
            string probe = Path.Combine(dir, $".amlich_write_test_{Guid.NewGuid():N}");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    private static async Task<string?> FetchStringAsync(string url, CancellationToken ct)
    {
        if (OperatingSystem.IsLinux())
        {
            string curlPath = File.Exists("/usr/bin/curl") ? "/usr/bin/curl" : "curl";
            var res = await RunLinuxProcessAsync(
                curlPath,
                ["-fsSL", "--connect-timeout", "8", "--max-time", "14", "-H", "Accept: application/vnd.github+json", "-A", "AmLichVietNam-Updater/2.5", "--", url],
                ct);
            if (res.Success) return res.Stdout;

            string wgetPath = File.Exists("/usr/bin/wget") ? "/usr/bin/wget" : "wget";
            var wres = await RunLinuxProcessAsync(
                wgetPath,
                ["-qO-", "--timeout=14", "--user-agent=AmLichVietNam-Updater/2.5", "--", url],
                ct);
            return wres.Success ? wres.Stdout : null;
        }

        using var resp = await LazyHttp.Value.GetAsync(url, ct);
        if (!resp.IsSuccessStatusCode) return null;
        return await resp.Content.ReadAsStringAsync(ct);
    }

    private static async Task<bool> DownloadViaLinuxNativeToolAsync(string url, string outputPath, CancellationToken ct)
    {
        string curlPath = File.Exists("/usr/bin/curl") ? "/usr/bin/curl" : "curl";
        var res = await RunLinuxProcessAsync(
            curlPath,
            ["-fsSL", "--connect-timeout", "10", "--max-time", "180", "-A", "AmLichVietNam-Updater/2.5", "-o", outputPath, "--", url],
            ct);
        if (res.Success && File.Exists(outputPath)) return true;

        string wgetPath = File.Exists("/usr/bin/wget") ? "/usr/bin/wget" : "wget";
        var wres = await RunLinuxProcessAsync(
            wgetPath,
            ["-q", "--timeout=30", "--user-agent=AmLichVietNam-Updater/2.5", "-O", outputPath, "--", url],
            ct);
        return wres.Success && File.Exists(outputPath);
    }

    private static async Task<(bool Success, string Stdout)> RunLinuxProcessAsync(string fileName, string[] args, CancellationToken ct)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8
            };
            foreach (string a in args) psi.ArgumentList.Add(a);

            using var proc = Process.Start(psi);
            if (proc is null) return (false, string.Empty);

            Task<string> outTask = proc.StandardOutput.ReadToEndAsync(ct);
            await proc.WaitForExitAsync(ct);
            string stdout = await outTask;
            return (proc.ExitCode == 0, stdout);
        }
        catch
        {
            return (false, string.Empty);
        }
    }
}
