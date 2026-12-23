namespace AmLichDesktop.Models;

public sealed record DailyForecastItem(
    DateTime Date,
    int WeatherCode,
    double MinTempC,
    double MaxTempC,
    int RainProbabilityPercent);

public sealed record WeatherInfo(
    string LocationName,
    double TemperatureC,
    double ApparentTemperatureC,
    double MinTemperatureC,
    double MaxTemperatureC,
    int HumidityPercent,
    double WindSpeedKmh,
    int WeatherCode,
    bool IsDay,
    string Description,
    string IconGlyph,
    DateTime UpdatedAt,
    IReadOnlyList<DailyForecastItem>? DailyForecast = null)
{
    public string TemperatureDisplay => $"{Math.Round(TemperatureC):0}°C";
    public string DetailsDisplay => $"Cảm giác {Math.Round(ApparentTemperatureC):0}° · Ẩm {HumidityPercent}% · Gió {Math.Round(WindSpeedKmh):0} km/h";
    public string RangeDisplay => $"↓{Math.Round(MinTemperatureC):0}° ↑{Math.Round(MaxTemperatureC):0}°";
}
