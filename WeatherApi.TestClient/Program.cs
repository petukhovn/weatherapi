using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .Build();

var endpoint = configuration["WeatherApi:Endpoint"];
var apiKeyHeader = configuration["WeatherApi:ApiKeyHeader"] ?? "X-API-Key";
var measurementCount = configuration.GetValue<int>("TestData:MeasurementCount");
var cities = configuration.GetSection("TestData:Cities").Get<string[]>();

var apiKey = Environment.GetEnvironmentVariable("ApiKey");

if (string.IsNullOrWhiteSpace(endpoint))
{
    Console.Error.WriteLine("API endpoint is missing from appsettings.json.");
    return;
}

if (measurementCount <= 0 || measurementCount > 1000000000)
{
    Console.Error.WriteLine("MeasurementCount must be greater than zero and less than or equal to 1,000,000,000.");
    return;
}

if (cities is null || cities.Length == 0)
{
    Console.Error.WriteLine("At least one city must be configured.");
    return;
}

if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.Error.WriteLine("ApiKey environment variable is missing.");
    return;
}

var measurements = GenerateMeasurements(measurementCount, cities);

var jsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
};

var jsonLines = string.Join(
    Environment.NewLine,
    measurements.Select(m => JsonSerializer.Serialize(m, jsonOptions)));

Console.WriteLine($"Generated {measurements.Count} measurements.");
Console.WriteLine("WeatherApi request:");
Console.WriteLine(jsonLines);
Console.WriteLine("Sending request to WeatherApi...");
Console.WriteLine();

using var httpClient = new HttpClient();

using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
request.Headers.TryAddWithoutValidation(apiKeyHeader, apiKey);
request.Content = new StringContent(
    jsonLines + Environment.NewLine,
    Encoding.UTF8,
    "application/x-ndjson");

try
{
    using var response = await httpClient.SendAsync(request);
    var responseBody = await response.Content.ReadAsStringAsync();

    Console.WriteLine($"HTTP Status: {(int)response.StatusCode} {response.StatusCode}");
    Console.WriteLine();
    Console.WriteLine("WeatherApi response:");
    Console.WriteLine(responseBody);

    response.EnsureSuccessStatusCode();
}
catch (HttpRequestException ex)
{
    Console.Error.WriteLine($"HTTP request failed: {ex.Message}");
}
catch (TaskCanceledException)
{
    Console.Error.WriteLine("The request timed out.");
}

static List<Measurement> GenerateMeasurements(int count, string[] cities)
{
    var random = new Random();
    return Enumerable.Range(0, count)
        .Select(_ => new Measurement
        {
            StationName = cities[random.Next(cities.Length)],
            Temperature = random.Next(-999, 1000) / 10.0
        }).ToList();
}

public class Measurement
{
    public string StationName { get; set; } = string.Empty;

    public double Temperature { get; set; }
}
