using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WeatherApi.Controllers;
using WeatherApi.Services;

namespace WeatherApi.unittests
{
    public class WeatherApiControllerTests
    {
        [SetUp]
        public void Setup()
        {
        }

        [Test]
        public async Task ProcessMeasurements_WhenLineIsInvalid_ReturnsBadRequest()
        {
            // Arrange
            var fakeProcessor = new FakeMeasurementLineProcessor
            {
                ErrorMessage = "Invalid JSON measurement."
            };

            var controller = CreateController(
                fakeProcessor,
                new FakeEntryProcessor(),
                "invalid-json-line\n");

            // Act
            var result = await controller.AggregateMeasurements();

            // Assert
            Assert.That(result, Is.TypeOf<BadRequestObjectResult>());

            var badRequest = (BadRequestObjectResult)result;

            Assert.That(badRequest.Value, Is.EqualTo("Invalid JSON measurement."));

            Assert.That(fakeProcessor.ProcessedLines, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task ProcessMeasurements_WhenLinesAreValid_ProcessesAllLines()
        {
            // Arrange
            var fakeProcessor = new FakeMeasurementLineProcessor();

            var controller = CreateController(
                fakeProcessor,
                new FakeEntryProcessor(),
                """
                {"stationName":"Hamburg","temperature":12.0}
                {"stationName":"Dublin","temperature":15.5}
                """);

            // Act
            var result = await controller.AggregateMeasurements();

            // Assert
            Assert.That(result, Is.Not.TypeOf<BadRequestObjectResult>());

            Assert.That(fakeProcessor.ProcessedLines, Has.Count.EqualTo(2));

            Assert.That(
                fakeProcessor.ProcessedLines[0],
                Is.EqualTo("""{"stationName":"Hamburg","temperature":12.0}"""));

            Assert.That(
                fakeProcessor.ProcessedLines[1],
                Is.EqualTo("""{"stationName":"Dublin","temperature":15.5}"""));
        }

        private static WeatherApiController CreateController(
            FakeMeasurementLineProcessor measurementLineProcessor,
            FakeEntryProcessor entryProcessor,
            string requestBody)
        {
            var httpContext = new DefaultHttpContext
            {
                Request =
                {
                    Body = new MemoryStream(Encoding.UTF8.GetBytes(requestBody))
                },
                Response =
                {
                    Body = new MemoryStream()
                }
            };

            return new WeatherApiController(measurementLineProcessor, entryProcessor)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = httpContext
                }
            };
        }

        private sealed class FakeMeasurementLineProcessor : IMeasurementLineProcessor
        {
            public string? ErrorMessage { get; set; }

            public List<string> ProcessedLines { get; } = [];

            public string? ProcessLine(
                string line,
                Dictionary<string, StationEntry> stations)
            {
                ProcessedLines.Add(line);

                return ErrorMessage;
            }
        }

        private sealed class FakeEntryProcessor : IEntryProcessor
        {
            public List<StationEntry> ProcessedEntries { get; } = [];

            public Task ProcessEntry(StationEntry entry, Stream outputStream, CancellationToken cancellationToken)
            {
                ProcessedEntries.Add(entry);
                return Task.CompletedTask;
            }
        }
    }
}
