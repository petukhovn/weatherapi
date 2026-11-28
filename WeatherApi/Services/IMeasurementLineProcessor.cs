namespace WeatherApi.Services;

public interface IMeasurementLineProcessor
{
    string? ProcessLine(string line, Dictionary<string, StationEntry> stations);
}
