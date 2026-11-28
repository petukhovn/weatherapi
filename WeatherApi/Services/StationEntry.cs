namespace WeatherApi.Services
{
    public sealed class StationEntry(string stationName)
    {
        public string StationName { get; } = stationName;

        public StationAccumulator Accumulator { get; } = new();
    }
}
