namespace WeatherApi.Models;

public sealed class WeatherMeasurement
{
    public required string? StationName { get; set; }

    public required decimal Temperature { get; set; }
}
