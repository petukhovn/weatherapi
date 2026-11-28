using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace WeatherApi.Services
{
    public sealed class EntryProcessor : IEntryProcessor
    {
        private static readonly byte[] nlBytes = "\n"u8.ToArray();
        private static readonly JsonWriterOptions WriterOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public async Task ProcessEntry(StationEntry entry, Stream stream, CancellationToken cancellationToken)
        {
            var accumulator = entry.Accumulator;

            using var memoryStream = new MemoryStream();

            using (var writer = new Utf8JsonWriter(memoryStream, WriterOptions))
            {
                writer.WriteStartObject();
                writer.WriteString("stationName", entry.StationName);
                writer.WritePropertyName("min");
                writer.WriteRawValue((accumulator.Min).ToString("F1", CultureInfo.InvariantCulture));
                writer.WritePropertyName("mean");
                writer.WriteRawValue(accumulator.Mean.ToString("F1", CultureInfo.InvariantCulture));
                writer.WritePropertyName("max");
                writer.WriteRawValue((accumulator.Max).ToString("F1", CultureInfo.InvariantCulture));
                writer.WriteEndObject();
                writer.Flush();
            }

            await stream.WriteAsync(memoryStream.ToArray(), cancellationToken);
            await stream.WriteAsync(nlBytes, cancellationToken);
        }
    }
}
