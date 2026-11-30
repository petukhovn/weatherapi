using Microsoft.Extensions.Configuration;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .Build();

var endpoint = configuration["WeatherApi:Endpoint"];
var apiKeyHeader = configuration["WeatherApi:ApiKeyHeader"] ?? "X-API-Key";
var measurementCount = configuration.GetValue<int>("TestData:MeasurementCount");
var measurementCountSource = "configuration value";
if (args.Length > 0)
{
    if (!int.TryParse(args[0], out measurementCount))
    {
        Console.Error.WriteLine("Measurement count argument must be an integer.");
        return;
    }
    measurementCountSource = "argument value";
}
string[] cities = configuration.GetSection("TestData:Cities").GetChildren().Select(c => c.Value)
    .Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c!).ToArray();
var progressIntervalText = configuration["TestData:ProgressInterval"];

var apiKey = Environment.GetEnvironmentVariable("ApiKey");

if (string.IsNullOrWhiteSpace(endpoint))
{
    Console.Error.WriteLine("API endpoint is missing from appsettings.json.");
    return;
}
if (measurementCount <= 0 || measurementCount > 1000000000)
{
    Console.Error.WriteLine($"Measurement count ({measurementCountSource}) must be greater than zero and less than or equal to 1,000,000,000.");
    return;
}
if (cities.Length == 0)
{
    Console.Error.WriteLine("At least one city must be configured.");
    return;
}
var progressInterval = int.TryParse(progressIntervalText, out var interval) && interval > 0
    ? interval
    : 1_000_000;
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.Error.WriteLine("ApiKey environment variable is missing.");
    return;
}


// --------------------------------------------------
// HTTP request
// --------------------------------------------------

using var cancellationSource = new CancellationTokenSource();

Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellationSource.Cancel();
    Console.WriteLine("\nCancellation requested...");
};

using var httpClient = new HttpClient();
httpClient.Timeout = Timeout.InfiniteTimeSpan;

using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
request.Headers.TryAddWithoutValidation(apiKeyHeader, apiKey);
request.Content = new JsonlMeasurementContent(measurementCount, cities, progressInterval);
request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/x-ndjson")
{
    CharSet = "utf-8"
};

// --------------------------------------------------
// Send request
// --------------------------------------------------

Console.WriteLine("WeatherApi Test Client");
Console.WriteLine("---------------------");
Console.WriteLine($"Endpoint:          {endpoint}");
Console.WriteLine($"Measurement count ({measurementCountSource}): {measurementCount:N0}");
Console.WriteLine($"Cities:            {cities.Length}");
Console.WriteLine($"Progress interval: {progressInterval:N0}");
Console.WriteLine();

var stopwatch = Stopwatch.StartNew();

try
{
    using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationSource.Token);

    stopwatch.Stop();

    Console.WriteLine();
    Console.WriteLine($"HTTP Status: {(int)response.StatusCode} {response.StatusCode}");
    Console.WriteLine($"Elapsed time: {stopwatch.Elapsed}");
    Console.WriteLine();

    var responseBody = await response.Content.ReadAsStringAsync(cancellationSource.Token);

    Console.WriteLine("WeatherApi response:");
    Console.WriteLine("--------------------");
    Console.WriteLine(responseBody);

    response.EnsureSuccessStatusCode();

    Console.WriteLine("--------------------");
    Console.WriteLine("Test completed successfully.");
}
catch (OperationCanceledException)
{
    stopwatch.Stop();
    Console.WriteLine($"Request cancelled after {stopwatch.Elapsed}.");
}
catch (HttpRequestException ex)
{
    stopwatch.Stop();
    Console.Error.WriteLine($"HTTP request failed: {ex.Message}");
}
catch (Exception ex)
{
    stopwatch.Stop();
    Console.Error.WriteLine($"Unexpected error: {ex.Message}");
}

// --------------------------------------------------
// Measurement model
// --------------------------------------------------

public sealed class Measurement
{
    public string StationName { get; set; } = string.Empty;

    public double Temperature { get; set; }
}

// --------------------------------------------------
// Streaming HTTP content
// --------------------------------------------------

public sealed class JsonlMeasurementContent : HttpContent
{
    private readonly int _measurementCount;
    private readonly string[] _cities;
    private readonly int _progressInterval;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public JsonlMeasurementContent(int measurementCount, string[] cities, int progressInterval)
    {
        _measurementCount = measurementCount;
        _cities = cities;
        _progressInterval = progressInterval;
    }

    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    {
        return SerializeToStreamAsync(stream, context, CancellationToken.None);
    }

    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context,
        CancellationToken cancellationToken)
    {
        var random = new Random();

        var stopwatch = Stopwatch.StartNew();

        await using var writer = new StreamWriter(
            stream,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            bufferSize: 64 * 1024,
            leaveOpen: true);

        for (var i = 1; i <= _measurementCount; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var measurement = new Measurement
            {
                StationName = _cities[random.Next(_cities.Length)],
                Temperature = random.Next(-999, 1000) / 10.0
            };
            var jsonLine = JsonSerializer.Serialize(measurement, JsonOptions);
            if (_measurementCount <= 100)
                Console.WriteLine($"[{i}] {jsonLine}");
            await writer.WriteLineAsync(jsonLine.AsMemory(), cancellationToken);

            // Report progress periodically.
            if (i % _progressInterval == 0 || i == _measurementCount)
            {
                await writer.FlushAsync(cancellationToken);
                var percentage = (double)i / _measurementCount * 100;
                Console.WriteLine($"Generated and streamed: {i:N0}/{_measurementCount:N0} ({percentage:F1}%) | Elapsed: {stopwatch.Elapsed}");
            }
        }

        // Make sure the final buffered data is sent.
        await writer.FlushAsync(cancellationToken);

        stopwatch.Stop();

        Console.WriteLine($"Finished streaming {_measurementCount:N0} measurements in {stopwatch.Elapsed}.");
    }
}