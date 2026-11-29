using System.Text;
using System.Text.Json;
using WeatherApi.Models;

namespace WeatherApi.Services
{
    public sealed class MeasurementLineProcessor : IMeasurementLineProcessor
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public string? ProcessLine(string line, Dictionary<string, StationEntry> stations)
        {
            WeatherMeasurement? measurement;

            try
            {
                measurement = JsonSerializer.Deserialize<WeatherMeasurement>(line, JsonOptions);
            }
            catch (JsonException)
            {
                return "Invalid JSON measurement.";
            }

            if (measurement is null || string.IsNullOrWhiteSpace(measurement.StationName))
                return "Invalid stationName.";

            var originalName = measurement.StationName;
            int stationByteLength = Encoding.UTF8.GetByteCount(originalName);
            if (stationByteLength < 1 || stationByteLength > 100)
                return "stationName must contain 1-100 UTF-8 bytes.";

            var scaledTemperature = measurement.Temperature * 10m;
            if (measurement.Temperature < -99.9m ||
                measurement.Temperature > 99.9m ||
                scaledTemperature != decimal.Truncate(scaledTemperature))
                return "Temperature must be between -99.9 and 99.9 with one decimal digit.";

            var normalizedName = StationNameNormalizer.Normalize(originalName);
            if (!stations.TryGetValue(normalizedName, out var entry))
            {
                entry = new StationEntry(normalizedName);
                stations.Add(normalizedName, entry);
            }

            entry.Accumulator.Add(measurement.Temperature);

            return null;
        }
    }
}
