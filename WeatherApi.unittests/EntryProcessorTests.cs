using System.Globalization;
using System.Text;
using System.Text.Json;
using WeatherApi.Services;

namespace WeatherApi.unittests
{
    [TestFixture]
    public class EntryProcessorTests
    {
        private EntryProcessor _processor = null!;

        [SetUp]
        public void SetUp()
        {
            _processor = new EntryProcessor();
        }

        [Test]
        public async Task ProcessEntry_WritesCorrectJson()
        {
            // Arrange
            var entry = CreateEntry("Hamburg", 10.1m, 10.2m, 10.3m);
            using var stream = new MemoryStream();

            // Act
            await _processor.ProcessEntry(entry, stream, CancellationToken.None);

            // Assert
            var json = Encoding.UTF8.GetString(stream.ToArray());
            Assert.That(json, Is.EqualTo("""{"stationName":"Hamburg","min":10.1,"mean":10.2,"max":10.3}""" + "\n"));
        }

        [Test]
        public async Task ProcessEntry_PreservesTrailingZeroes()
        {
            // Arrange
            var entry = CreateEntry("Dublin", 10.0m, 20.0m, 30.0m);
            using var stream = new MemoryStream();

            // Act
            await _processor.ProcessEntry(entry, stream, CancellationToken.None);

            // Assert
            var json = Encoding.UTF8.GetString(stream.ToArray());
            Assert.That(json, Is.EqualTo("""{"stationName":"Dublin","min":10.0,"mean":20.0,"max":30.0}""" + "\n"));
        }

        [Test]
        public async Task ProcessEntry_DoesNotEscapeApostrophes()
        {
            // Arrange
            var entry = CreateEntry("St. John's", 10.0m);
            using var stream = new MemoryStream();

            // Act
            await _processor.ProcessEntry(entry, stream, CancellationToken.None);

            // Assert
            var json = Encoding.UTF8.GetString(stream.ToArray());
            Assert.That(json, Does.Contain("\"stationName\":\"St. John's\""));
            Assert.That(json, Does.Not.Contain("\\u0027"));
        }

        [Test]
        public async Task ProcessEntry_UsesInvariantDecimalSeparator()
        {
            // Arrange
            var entry = CreateEntry("Paris", 12.5m);
            using var stream = new MemoryStream();
            var originalCulture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");

                // Act
                await _processor.ProcessEntry(entry, stream, CancellationToken.None);

                // Assert
                var json = Encoding.UTF8.GetString(stream.ToArray());
                Assert.That(json, Is.EqualTo("""{"stationName":"Paris","min":12.5,"mean":12.5,"max":12.5}""" + "\n"));
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [Test]
        public async Task ProcessEntry_WritesValidJsonAndNewline()
        {
            // Arrange
            var entry = CreateEntry("Oslo", -99.9m, 99.9m);
            using var stream = new MemoryStream();

            // Act
            await _processor.ProcessEntry(entry, stream, CancellationToken.None);

            // Assert
            var output = Encoding.UTF8.GetString(stream.ToArray());
            Assert.That(output, Does.EndWith("\n"));
            using var jsonDocument = JsonDocument.Parse(output.TrimEnd('\n'));
            var root = jsonDocument.RootElement;
            Assert.That(root.GetProperty("stationName").GetString(), Is.EqualTo("Oslo"));
            Assert.That(root.GetProperty("mean").GetDecimal(), Is.EqualTo(0m));
            Assert.That(root.GetProperty("min").GetDecimal(), Is.EqualTo(-99.9m));
            Assert.That(root.GetProperty("max").GetDecimal(), Is.EqualTo(99.9m));
        }

        [Test]
        public void ProcessEntry_WhenCancelled_ThrowsOperationCanceledException()
        {
            // Arrange
            var entry = CreateEntry("Hamburg", 10.0m);
            using var stream = new MemoryStream();
            using var cancellationSource = new CancellationTokenSource();

            cancellationSource.Cancel();

            // Act & Assert
            Assert.ThrowsAsync<TaskCanceledException>(async () =>
                await _processor.ProcessEntry(entry, stream, cancellationSource.Token));
        }

        private static StationEntry CreateEntry(string stationName, params decimal[] temperatures)
        {
            var entry = new StationEntry(stationName);

            foreach (var temperature in temperatures)
                entry.Accumulator.Add(temperature);

            return entry;
        }
    }
}
