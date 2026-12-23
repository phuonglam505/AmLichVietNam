using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using AmLichDesktop.Models;

namespace AmLichDesktop.Services;

public static class WeatherService
{
    private const string UserAgentWindows = "AmLichDesktop/1.3 (Vietnamese Desktop Calendar; Windows)";
    private const string UserAgentLinux = "AmLichDesktop/1.3 (Vietnamese Desktop Calendar; Linux)";

    // Lazily initialized ONLY on non-Linux so Linux never loads .NET's OpenSSL shim
    // (which aborts on Ubuntu 26.04+ where only OpenSSL 4 / libssl.so.4 is installed).
    private static readonly Lazy<HttpClient> LazyHttp = new(() =>
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgentWindows);
        return client;
    });

    private static async Task<string?> GetStringAsync(
        string url,
        bool throwOnError,
        CancellationToken cancellationToken)
    {
        if (OperatingSystem.IsLinux())
        {
            return await GetStringViaLinuxNativeToolAsync(url, throwOnError, cancellationToken);
        }

        using var response = await LazyHttp.Value.GetAsync(url, cancellationToken);
        if (throwOnError)
        {
            response.EnsureSuccessStatusCode();
        }
        else if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    private static async Task<string?> GetStringViaLinuxNativeToolAsync(
        string url,
        bool throwOnError,
        CancellationToken cancellationToken)
    {
        string curlPath = File.Exists("/usr/bin/curl") ? "/usr/bin/curl" : "curl";
        var curlResult = await TryRunLinuxHttpCommandAsync(
            curlPath,
            ["-fsSL", "--connect-timeout", "8", "--max-time", "12", "-A", UserAgentLinux, "--", url],
            cancellationToken);

        if (curlResult.ToolFound)
        {
            if (curlResult.Success) return curlResult.Stdout;
            if (throwOnError)
                throw new HttpRequestException($"curl failed ({curlResult.ExitCode}): {curlResult.Stderr}");
            return null;
        }

        // Graceful fallback to wget if curl is not installed
        string wgetPath = File.Exists("/usr/bin/wget") ? "/usr/bin/wget" : "wget";
        var wgetResult = await TryRunLinuxHttpCommandAsync(
            wgetPath,
            ["-qO-", "--timeout=12", $"--user-agent={UserAgentLinux}", "--", url],
            cancellationToken);

        if (wgetResult.ToolFound && wgetResult.Success)
        {
            return wgetResult.Stdout;
        }

        if (throwOnError)
        {
            throw new HttpRequestException(
                wgetResult.ToolFound
                    ? $"wget failed ({wgetResult.ExitCode}): {wgetResult.Stderr}"
                    : "Neither curl nor wget is available for HTTPS requests on Linux.");
        }

        return null;
    }

    private static async Task<(bool ToolFound, bool Success, int ExitCode, string Stdout, string Stderr)> TryRunLinuxHttpCommandAsync(
        string fileName,
        string[] args,
        CancellationToken cancellationToken)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (string arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        Process? proc;
        try
        {
            proc = Process.Start(psi);
        }
        catch
        {
            return (false, false, -1, string.Empty, string.Empty);
        }

        if (proc is null)
        {
            return (false, false, -1, string.Empty, string.Empty);
        }

        using var ownedProc = proc;
        using var reg = cancellationToken.Register(() =>
        {
            try
            {
                if (!ownedProc.HasExited) ownedProc.Kill(entireProcessTree: true);
            }
            catch { }
        });

        Task<string> stdoutTask = ownedProc.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> stderrTask = ownedProc.StandardError.ReadToEndAsync(cancellationToken);
        await Task.WhenAll(stdoutTask, stderrTask);
        await ownedProc.WaitForExitAsync(cancellationToken);

        return (true, ownedProc.ExitCode == 0, ownedProc.ExitCode, stdoutTask.Result, stderrTask.Result.Trim());
    }

    public static async Task<(double Lat, double Lon, string LocationName)> ResolveLocationAsync(
        string? cityQuery,
        CancellationToken cancellationToken = default)
    {
        string trimmed = (cityQuery ?? string.Empty).Trim();

        if (!string.IsNullOrEmpty(trimmed) &&
            !trimmed.Equals("tự động", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            // 1. OpenStreetMap Nominatim supports exact Vietnamese ward/commune/province names (including 2025 mergers)
            var nominatim = await GeocodeNominatimAsync(trimmed, vietnamOnly: true, cancellationToken)
                            ?? await GeocodeNominatimAsync(trimmed, vietnamOnly: false, cancellationToken);
            if (nominatim.HasValue)
            {
                return nominatim.Value;
            }

            // 2. Fallback to Open-Meteo Geocoding
            var geo = await GeocodeOpenMeteoAsync(trimmed, cancellationToken);
            if (geo.HasValue)
            {
                return geo.Value;
            }
        }

        // Auto-detect current live location (Windows 11 GPS/Wi-Fi first, then IP fallback)
        var detected = await DetectCurrentLocationAsync(cancellationToken);
        if (detected.HasValue)
        {
            return (detected.Value.Lat, detected.Value.Lon, detected.Value.LocationName);
        }

        // Graceful fallback: Hà Nội, Việt Nam
        return (21.0285, 105.8542, "Hà Nội");
    }

    public static async Task<(double Lat, double Lon, string LocationName, bool IsApproximateIp)?> DetectCurrentLocationAsync(
        CancellationToken cancellationToken = default)
    {
        // Priority 1: Native Windows Location API (COM LocationApi.dll — GPS / Wi-Fi / Windows Default Location)
        // Zero extra dependencies (~0 KB overhead). ErrorRadius > 5000m means Windows only had a rough IP-level fix.
        var winLoc = await WindowsLocationHelper.TryGetLocationAsync(TimeSpan.FromSeconds(5), cancellationToken);
        if (winLoc.HasValue)
        {
            bool isRoughIp = winLoc.Value.ErrorRadiusMeters > 5000;
            string? exactViName = await ReverseGeocodeNominatimAsync(winLoc.Value.Latitude, winLoc.Value.Longitude, cancellationToken)
                                  ?? await ReverseGeocodeBigDataCloudAsync(winLoc.Value.Latitude, winLoc.Value.Longitude, cancellationToken);
            string label = exactViName ?? "Vị trí hiện tại";
            if (isRoughIp)
            {
                label = $"{label} (IP)";
            }
            return (winLoc.Value.Latitude, winLoc.Value.Longitude, label, IsApproximateIp: isRoughIp);
        }

        // Priority 2: Public IP geolocation fallback (only when Windows Location Service is disabled/unavailable)
        var ipLoc = await DetectLocationByIpWhoAsync(cancellationToken)
                    ?? await DetectLocationByIpApiAsync(cancellationToken);
        if (!ipLoc.HasValue) return null;

        var (lat, lon, fallbackName) = ipLoc.Value;
        string? viName = await ReverseGeocodeNominatimAsync(lat, lon, cancellationToken)
                         ?? await ReverseGeocodeBigDataCloudAsync(lat, lon, cancellationToken);
        string resolved = !string.IsNullOrWhiteSpace(viName) ? viName : fallbackName;
        return (lat, lon, $"{resolved} (IP)", IsApproximateIp: true);
    }

    public static async Task<WeatherInfo> FetchWeatherAsync(
        double latitude,
        double longitude,
        string locationName,
        CancellationToken cancellationToken = default)
    {
        string latStr = latitude.ToString("0.####", CultureInfo.InvariantCulture);
        string lonStr = longitude.ToString("0.####", CultureInfo.InvariantCulture);

        string url =
            $"https://api.open-meteo.com/v1/forecast?latitude={latStr}&longitude={lonStr}" +
            "&current=temperature_2m,relative_humidity_2m,apparent_temperature,is_day,weather_code,wind_speed_10m" +
            "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&forecast_days=5&timezone=auto";

        string json = await GetStringAsync(url, throwOnError: true, cancellationToken)
                      ?? throw new HttpRequestException("Empty response from Open-Meteo.");
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var current = root.GetProperty("current");
        double temp = current.GetProperty("temperature_2m").GetDouble();
        double feelsLike = current.GetProperty("apparent_temperature").GetDouble();
        int humidity = (int)Math.Round(current.GetProperty("relative_humidity_2m").GetDouble());
        double wind = current.GetProperty("wind_speed_10m").GetDouble();
        int code = current.GetProperty("weather_code").GetInt32();
        bool isDay = current.GetProperty("is_day").GetInt32() == 1;

        double minTemp = temp;
        double maxTemp = temp;
        var dailyForecast = new List<DailyForecastItem>(5);
        if (root.TryGetProperty("daily", out var daily))
        {
            bool hasMin = daily.TryGetProperty("temperature_2m_min", out var mins);
            bool hasMax = daily.TryGetProperty("temperature_2m_max", out var maxs);
            bool hasTimes = daily.TryGetProperty("time", out var times);
            bool hasCodes = daily.TryGetProperty("weather_code", out var codes);
            bool hasRain = daily.TryGetProperty("precipitation_probability_max", out var rains);

            if (hasMin && mins.GetArrayLength() > 0) minTemp = mins[0].GetDouble();
            if (hasMax && maxs.GetArrayLength() > 0) maxTemp = maxs[0].GetDouble();

            int count = hasTimes ? Math.Min(5, times.GetArrayLength()) : 0;
            for (int i = 0; i < count; i++)
            {
                DateTime dayDate = DateTime.TryParseExact(
                    times[i].GetString(),
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedDate)
                    ? parsedDate
                    : DateTime.Today.AddDays(i);

                int dCode = (hasCodes && i < codes.GetArrayLength() && codes[i].ValueKind == JsonValueKind.Number)
                    ? codes[i].GetInt32()
                    : code;
                double dMin = (hasMin && i < mins.GetArrayLength() && mins[i].ValueKind == JsonValueKind.Number)
                    ? mins[i].GetDouble()
                    : minTemp;
                double dMax = (hasMax && i < maxs.GetArrayLength() && maxs[i].ValueKind == JsonValueKind.Number)
                    ? maxs[i].GetDouble()
                    : maxTemp;
                int dRain = (hasRain && i < rains.GetArrayLength() && rains[i].ValueKind == JsonValueKind.Number)
                    ? (int)Math.Round(rains[i].GetDouble())
                    : 0;

                dailyForecast.Add(new DailyForecastItem(dayDate, dCode, dMin, dMax, Math.Clamp(dRain, 0, 100)));
            }
        }

        var (description, icon) = MapWeatherCode(code, isDay);

        return new WeatherInfo(
            LocationName: locationName,
            TemperatureC: temp,
            ApparentTemperatureC: feelsLike,
            MinTemperatureC: minTemp,
            MaxTemperatureC: maxTemp,
            HumidityPercent: humidity,
            WindSpeedKmh: wind,
            WeatherCode: code,
            IsDay: isDay,
            Description: description,
            IconGlyph: icon,
            UpdatedAt: DateTime.Now,
            DailyForecast: dailyForecast);
    }

    private static async Task<(double Lat, double Lon, string Name)?> GeocodeNominatimAsync(
        string query,
        bool vietnamOnly,
        CancellationToken cancellationToken)
    {
        try
        {
            string encoded = Uri.EscapeDataString(query);
            string countryParam = vietnamOnly ? "&countrycodes=vn" : string.Empty;
            string url = $"https://nominatim.openstreetmap.org/search?q={encoded}&format=json&addressdetails=1&limit=1{countryParam}&accept-language=vi";

            string? json = await GetStringAsync(url, throwOnError: false, cancellationToken);
            if (string.IsNullOrWhiteSpace(json)) return null;

            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0)
                return null;

            var first = doc.RootElement[0];
            if (!double.TryParse(first.GetProperty("lat").GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double lat) ||
                !double.TryParse(first.GetProperty("lon").GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double lon))
            {
                return null;
            }

            string formattedName = FormatNominatimAddress(first, query);
            return (lat, lon, formattedName);
        }
        catch
        {
            return null;
        }
    }

    private static async Task<string?> ReverseGeocodeNominatimAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken)
    {
        try
        {
            string latStr = latitude.ToString("0.#####", CultureInfo.InvariantCulture);
            string lonStr = longitude.ToString("0.#####", CultureInfo.InvariantCulture);
            string url = $"https://nominatim.openstreetmap.org/reverse?lat={latStr}&lon={lonStr}&format=json&addressdetails=1&zoom=14&accept-language=vi";

            string? json = await GetStringAsync(url, throwOnError: false, cancellationToken);
            if (string.IsNullOrWhiteSpace(json)) return null;

            using var doc = JsonDocument.Parse(json);
            return FormatNominatimAddress(doc.RootElement, string.Empty);
        }
        catch
        {
            return null;
        }
    }

    private static string FormatNominatimAddress(JsonElement element, string fallback)
    {
        if (element.TryGetProperty("address", out var addr))
        {
            string? ward = FirstNonEmpty(addr, "suburb", "quarter", "village", "town", "city_district", "county");
            string? cityOrProvince = FirstNonEmpty(addr, "state", "province", "city");

            if (!string.IsNullOrEmpty(ward) && !string.IsNullOrEmpty(cityOrProvince) &&
                !ward.Equals(cityOrProvince, StringComparison.OrdinalIgnoreCase))
            {
                return $"{ward}, {cityOrProvince}";
            }
            if (!string.IsNullOrEmpty(ward)) return ward;
            if (!string.IsNullOrEmpty(cityOrProvince)) return cityOrProvince;
        }

        if (element.TryGetProperty("display_name", out var display))
        {
            string full = display.GetString() ?? string.Empty;
            var parts = full.Split(',').Select(p => p.Trim()).Where(p => !string.IsNullOrEmpty(p) && p != "Việt Nam").Take(2).ToList();
            if (parts.Count > 0) return string.Join(", ", parts);
        }

        return fallback;
    }

    private static string? FirstNonEmpty(JsonElement obj, params string[] keys)
    {
        foreach (string key in keys)
        {
            if (obj.TryGetProperty(key, out var prop))
            {
                string? val = prop.GetString()?.Trim();
                if (!string.IsNullOrEmpty(val)) return val;
            }
        }
        return null;
    }

    private static async Task<(double Lat, double Lon, string Name)?> GeocodeOpenMeteoAsync(
        string cityName,
        CancellationToken cancellationToken)
    {
        try
        {
            string encoded = Uri.EscapeDataString(cityName);
            string url = $"https://geocoding-api.open-meteo.com/v1/search?name={encoded}&count=1&language=vi&format=json";
            string? json = await GetStringAsync(url, throwOnError: false, cancellationToken);
            if (string.IsNullOrWhiteSpace(json)) return null;

            using var doc = JsonDocument.Parse(json);

            if (!doc.RootElement.TryGetProperty("results", out var results) || results.GetArrayLength() == 0)
                return null;

            var first = results[0];
            double lat = first.GetProperty("latitude").GetDouble();
            double lon = first.GetProperty("longitude").GetDouble();
            string name = first.TryGetProperty("name", out var n) ? n.GetString() ?? cityName : cityName;
            return (lat, lon, name);
        }
        catch
        {
            return null;
        }
    }

    private static async Task<(double Lat, double Lon, string Name)?> DetectLocationByIpWhoAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            string? json = await GetStringAsync("https://ipwho.is/", throwOnError: false, cancellationToken);
            if (string.IsNullOrWhiteSpace(json)) return null;

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("success", out var ok) && !ok.GetBoolean())
                return null;

            double lat = root.GetProperty("latitude").GetDouble();
            double lon = root.GetProperty("longitude").GetDouble();
            string city = root.TryGetProperty("city", out var c) && !string.IsNullOrWhiteSpace(c.GetString())
                ? c.GetString()!
                : "Vị trí hiện tại";
            return (lat, lon, city);
        }
        catch
        {
            return null;
        }
    }

    private static async Task<(double Lat, double Lon, string Name)?> DetectLocationByIpApiAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            string? json = await GetStringAsync("http://ip-api.com/json/?fields=status,city,regionName,lat,lon&lang=vi", throwOnError: false, cancellationToken);
            if (string.IsNullOrWhiteSpace(json)) return null;

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!root.TryGetProperty("status", out var st) || st.GetString() != "success")
                return null;

            double lat = root.GetProperty("lat").GetDouble();
            double lon = root.GetProperty("lon").GetDouble();
            string city = root.TryGetProperty("city", out var c) && !string.IsNullOrWhiteSpace(c.GetString())
                ? c.GetString()!
                : "Vị trí hiện tại";
            return (lat, lon, city);
        }
        catch
        {
            return null;
        }
    }

    private static async Task<string?> ReverseGeocodeBigDataCloudAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken)
    {
        try
        {
            string latStr = latitude.ToString("0.####", CultureInfo.InvariantCulture);
            string lonStr = longitude.ToString("0.####", CultureInfo.InvariantCulture);
            string url = $"https://api.bigdatacloud.net/data/reverse-geocode-client?latitude={latStr}&longitude={lonStr}&localityLanguage=vi";

            string? json = await GetStringAsync(url, throwOnError: false, cancellationToken);
            if (string.IsNullOrWhiteSpace(json)) return null;

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            string city = root.TryGetProperty("city", out var c) ? (c.GetString() ?? string.Empty).Trim() : string.Empty;
            string locality = root.TryGetProperty("locality", out var l) ? (l.GetString() ?? string.Empty).Trim() : string.Empty;
            string region = root.TryGetProperty("principalSubdivision", out var r) ? (r.GetString() ?? string.Empty).Trim() : string.Empty;

            string primary = !string.IsNullOrEmpty(city) ? city : locality;
            if (!string.IsNullOrEmpty(primary) && !string.IsNullOrEmpty(region) &&
                !primary.Equals(region, StringComparison.OrdinalIgnoreCase))
            {
                return $"{primary}, {region}";
            }
            return !string.IsNullOrEmpty(primary) ? primary : (!string.IsNullOrEmpty(region) ? region : null);
        }
        catch
        {
            return null;
        }
    }

    public static (string Description, string Icon) MapWeatherCode(int code, bool isDay) => code switch
    {
        0 => ("Trời quang", isDay ? "☀" : "🌙"),
        1 => ("Hầu như quang đãng", isDay ? "🌤" : "🌙"),
        2 => ("Có mây rải rác", isDay ? "⛅" : "☁"),
        3 => ("Nhiều mây", "☁"),
        45 or 48 => ("Có sương mù", "🌫"),
        51 or 53 or 55 => ("Mưa phùn", "🌦"),
        56 or 57 => ("Mưa phùn lạnh", "🌧"),
        61 => ("Mưa nhẹ", "🌦"),
        63 => ("Mưa vừa", "🌧"),
        65 => ("Mưa to", "🌧"),
        66 or 67 => ("Mưa lạnh", "🌧"),
        71 or 73 or 75 or 77 => ("Có tuyết", "❄"),
        80 or 81 => ("Mưa rào nhẹ", "🌦"),
        82 => ("Mưa rào to", "⛈"),
        85 or 86 => ("Mưa tuyết", "❄"),
        95 => ("Mưa dông", "⛈"),
        96 or 99 => ("Dông kèm mưa đá", "⛈"),
        _ => ("Thời tiết ổn định", isDay ? "🌤" : "🌙")
    };
}
