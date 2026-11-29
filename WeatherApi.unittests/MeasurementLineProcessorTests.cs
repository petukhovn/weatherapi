using System.Text.Json;
using WeatherApi.Services;

namespace WeatherApi.unittests
{
    [TestFixture]
    public class MeasurementLineProcessorTests
    {
        private MeasurementLineProcessor _processor = null!;
        private Dictionary<string, StationEntry> _stations = null!;

        [SetUp]
        public void SetUp()
        {
            _processor = new MeasurementLineProcessor();
            _stations = new Dictionary<string, StationEntry>(StringComparer.OrdinalIgnoreCase);
        }

        [Test]
        public void ProcessLine_WithValidMeasurement_ReturnsNull()
        {
            var result = _processor.ProcessLine("""{"stationName":"Hamburg","temperature":12.3}""", _stations);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void ProcessLine_WithValidMeasurement_AddsStation()
        {
            _processor.ProcessLine("""{"stationName":"Hamburg","temperature":12.3}""", _stations);

            Assert.That(_stations, Contains.Key("Hamburg"));

            var entry = _stations["Hamburg"];

            Assert.That(entry.StationName, Is.EqualTo("Hamburg"));
            Assert.That(entry.Accumulator.Min, Is.EqualTo(12.3m));
            Assert.That(entry.Accumulator.Max, Is.EqualTo(12.3m));
            Assert.That(entry.Accumulator.Mean, Is.EqualTo(12.3m));
        }

        [Test]
        public void ProcessLine_WithDifferentPropertyNameCasing_AcceptsMeasurement()
        {
            var result = _processor.ProcessLine("""{"STATIONNAME":"Hamburg","TEMPERATURE":12.3}""", _stations);

            Assert.That(result, Is.Null);
            Assert.That(_stations, Contains.Key("Hamburg"));
        }

        [TestCase("not JSON")]
        [TestCase("""{"stationName":"Hamburg","temperature":}""")]
        [TestCase("""{"stationName":"Hamburg","temperature":12.3""")]
        [TestCase("""{"temperature":12.3}""")]
        public void ProcessLine_WithInvalidJson_ReturnsError(string line)
        {
            var result = _processor.ProcessLine(line, _stations);

            Assert.That(result, Is.EqualTo("Invalid JSON measurement."));
            Assert.That(_stations, Is.Empty);
        }

        [TestCase("null")]
        [TestCase("""{"stationName":null,"temperature":12.3}""")]
        [TestCase("""{"stationName":"","temperature":12.3}""")]
        [TestCase("""{"stationName":" ","temperature":12.3}""")]
        public void ProcessLine_WithMissingOrEmptyStationName_ReturnsError(string line)
        {
            var result = _processor.ProcessLine(line, _stations);

            Assert.That(result, Is.EqualTo("Invalid stationName."));
            Assert.That(_stations, Is.Empty);
        }

        [TestCase("é", 2)]
        [TestCase("€", 3)]
        [TestCase("Hamburg", 7)]
        public void ProcessLine_WithStationNameWithinByteLimit_AcceptsMeasurement(
            string stationName,
            int expectedByteLength)
        {
            Assert.That(
                System.Text.Encoding.UTF8.GetByteCount(stationName),
                Is.EqualTo(expectedByteLength));

            var line = JsonSerializer.Serialize(new
            {
                stationName,
                temperature = 12.3m
            });

            var result = _processor.ProcessLine(line, _stations);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void ProcessLine_WithStationNameOfExactly100Utf8Bytes_AcceptsMeasurement()
        {
            var stationName = new string('a', 100);
            var line = JsonSerializer.Serialize(new
            {
                stationName,
                temperature = 12.3m
            });

            var result = _processor.ProcessLine(line, _stations);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void ProcessLine_WithStationNameOver100Utf8Bytes_ReturnsError()
        {
            var stationName = new string('a', 101);
            var line = JsonSerializer.Serialize(new
            {
                stationName,
                temperature = 12.3m
            });

            var result = _processor.ProcessLine(line, _stations);

            Assert.That(result, Is.EqualTo("stationName must contain 1-100 UTF-8 bytes."));
            Assert.That(_stations, Is.Empty);
        }

        [TestCase(-99.9)]
        [TestCase(-0.1)]
        [TestCase(0.0)]
        [TestCase(0.1)]
        [TestCase(99.9)]
        public void ProcessLine_WithValidTemperature_AcceptsMeasurement(double temperature)
        {
            var line = JsonSerializer.Serialize(new
            {
                stationName = "Hamburg",
                temperature = (decimal)temperature
            });

            var result = _processor.ProcessLine(line, _stations);

            Assert.That(result, Is.Null);
        }

        [TestCase(-100.0)]
        [TestCase(100.0)]
        [TestCase(-99.91)]
        [TestCase(99.91)]
        [TestCase(12.34)]
        [TestCase(0.01)]
        public void ProcessLine_WithInvalidTemperature_ReturnsError(double temperature)
        {
            var line = JsonSerializer.Serialize(new
            {
                stationName = "Hamburg",
                temperature = (decimal)temperature
            });

            var result = _processor.ProcessLine(line, _stations);

            Assert.That(result, Is.EqualTo("Temperature must be between -99.9 and 99.9 with one decimal digit."));
            Assert.That(_stations, Is.Empty);
        }

        [Test]
        public void ProcessLine_WithCasingVariants_AggregatesIntoSameStation()
        {
            _processor.ProcessLine("""{"stationName":"hamburg","temperature":10.0}""", _stations);
            _processor.ProcessLine("""{"stationName":"HAMBURG","temperature":20.0}""", _stations);
            _processor.ProcessLine("""{"stationName":"Hamburg","temperature":30.0}""", _stations);

            Assert.That(_stations, Has.Count.EqualTo(1));

            var entry = _stations["Hamburg"];

            Assert.That(entry.Accumulator.Min, Is.EqualTo(10.0m));
            Assert.That(entry.Accumulator.Max, Is.EqualTo(30.0m));
            Assert.That(entry.Accumulator.Mean, Is.EqualTo(20.0m));
        }

        [Test]
        public void ProcessLine_WithDifferentStationNames_CreatesSeparateEntries()
        {
            _processor.ProcessLine("""{"stationName":"Hamburg","temperature":10.0}""", _stations);
            _processor.ProcessLine("""{"stationName":"Berlin","temperature":20.0}""", _stations);

            Assert.That(_stations, Has.Count.EqualTo(2));
            Assert.That(_stations, Contains.Key("Hamburg"));
            Assert.That(_stations, Contains.Key("Berlin"));
        }

        [Test]
        public void ProcessLine_NormalizesStationNameToCamelCase()
        {
            _processor.ProcessLine("""{"stationName":"nEW yORK","temperature":12.0}""", _stations);

            Assert.That(_stations, Contains.Key("New York"));
            Assert.That(_stations["New York"].StationName, Is.EqualTo("New York"));
        }

        [Test]
        public void ProcessLine_NormalizesPunctuationWithoutSplittingWords()
        {
            _processor.ProcessLine("""{"stationName":"ST. JOHN'S","temperature":12.0}""", _stations);

            Assert.That(_stations, Contains.Key("St. John's"));
        }

        [Test]
        public void ProcessLine_WithNameVariantsAfterNormalization_AggregatesTogether()
        {
            _processor.ProcessLine("""{"stationName":"st. john's","temperature":10.0}""", _stations);
            _processor.ProcessLine("""{"stationName":"ST. JOHN'S","temperature":20.0}""", _stations);

            Assert.That(_stations, Has.Count.EqualTo(1));
            Assert.That(_stations, Contains.Key("St. John's"));

            Assert.That(_stations["St. John's"].Accumulator.Mean, Is.EqualTo(15.0m));
        }

        [Test]
        public void ProcessLine_WithInvalidMeasurement_DoesNotChangeExistingStation()
        {
            _processor.ProcessLine("""{"stationName":"Hamburg","temperature":10.0}""", _stations);
            var result = _processor.ProcessLine("""{"stationName":"Hamburg","temperature":100.0}""", _stations);

            Assert.That(result, Is.Not.Null);
            Assert.That(_stations, Has.Count.EqualTo(1));

            var entry = _stations["Hamburg"];

            Assert.That(entry.Accumulator.Min, Is.EqualTo(10.0m));
            Assert.That(entry.Accumulator.Max, Is.EqualTo(10.0m));
            Assert.That(entry.Accumulator.Mean, Is.EqualTo(10.0m));
        }
    }
}
