using System.Text.Encodings.Web;
using System.Text.Json;

namespace WeatherApi.Services
{
    public class EntryProcessorJsonSerializer
    {
        private static readonly JsonSerializerOptions OutputOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public async Task ProcessEntry(StationEntry entry, Stream stream, CancellationToken cancellationToken)
        {
            var accumulator = entry.Accumulator;

            var result = new
            {
                stationName = entry.StationName,
                min = accumulator.Min,
                mean = Math.Round(accumulator.Mean, 1, MidpointRounding.AwayFromZero),
                max = accumulator.Max
            };

            await JsonSerializer.SerializeAsync(stream, result, OutputOptions, cancellationToken);
        }
    }
}
