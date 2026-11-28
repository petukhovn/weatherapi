namespace WeatherApi.Models;

public sealed class WeatherStatistics
{
    public required string StationName { get; init; }

    public decimal Min { get; init; }

    public decimal Mean { get; init; }

    public decimal Max { get; init; }
}
