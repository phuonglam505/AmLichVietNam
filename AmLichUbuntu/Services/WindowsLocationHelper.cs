namespace AmLichDesktop.Services;

/// <summary>
/// Cross-platform stub for Linux/Ubuntu: WeatherService falls back cleanly to
/// OpenStreetMap Nominatim + public IP geolocation when Windows Location COM is absent.
/// </summary>
public static class WindowsLocationHelper
{
    public static Task<(double Latitude, double Longitude, double ErrorRadiusMeters)?> TryGetLocationAsync(
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<(double Latitude, double Longitude, double ErrorRadiusMeters)?>(null);
    }
}
