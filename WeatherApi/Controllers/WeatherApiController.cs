using Microsoft.AspNetCore.Mvc;
using System.Text;
using WeatherApi.Services;

namespace WeatherApi.Controllers;

[ApiController]
[Route("api/weather")]
public sealed class WeatherApiController : ControllerBase
{
    private IMeasurementLineProcessor _measurementLineProcessor;
    private IEntryProcessor _entryProcessor;

    public WeatherApiController(IMeasurementLineProcessor measurementLineProcessor, IEntryProcessor entryProcessor)
    {
        _measurementLineProcessor = measurementLineProcessor;
        _entryProcessor = entryProcessor;
    }

    [HttpPost("aggregatemeasurements")]
    [Consumes("application/x-ndjson", "application/jsonl")]
    public async Task<IActionResult> AggregateMeasurements()
    {
        var stations = new Dictionary<string, StationEntry>(StringComparer.OrdinalIgnoreCase);

        using var reader = new StreamReader(
            Request.Body,
            new UTF8Encoding(false, true),
            detectEncodingFromByteOrderMarks: false,
            bufferSize: 64 * 1024,
            leaveOpen: true);

        try
        {
            string? line;
            while ((line = await reader.ReadLineAsync(HttpContext.RequestAborted)) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var error = _measurementLineProcessor.ProcessLine(line, stations);
                if (error is not null)
                    return BadRequest(error);
            }
        }
        catch (DecoderFallbackException)
        {
            return BadRequest("Input must contain valid UTF-8.");
        }

        Response.StatusCode = StatusCodes.Status200OK;
        Response.ContentType = "application/x-ndjson; charset=utf-8";

        var cancellationToken = HttpContext.RequestAborted;
        foreach (var entry in stations.Values.OrderBy(x => x.StationName, StringComparer.OrdinalIgnoreCase))
        {
            await _entryProcessor.ProcessEntry(entry, Response.Body, cancellationToken);
        }

        return new EmptyResult();
    }
}
