using System.Security.Cryptography;
using System.Text;

namespace WeatherApi.Middleware;

public sealed class ApiKeyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly byte[] _configuredKey;

    public ApiKeyMiddleware(
        RequestDelegate next,
        IConfiguration configuration)
    {
        _next = next;

        var apiKey = configuration["ApiKey"];

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("API key is not configured.");
        }

        _configuredKey = Encoding.UTF8.GetBytes(apiKey);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Headers.TryGetValue("X-API-Key", out var suppliedKey) || suppliedKey.Count != 1)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Missing or invalid API key.");
            return;
        }

        var suppliedBytes = Encoding.UTF8.GetBytes(suppliedKey[0] ?? string.Empty);

        if (!CryptographicOperations.FixedTimeEquals(_configuredKey, suppliedBytes))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;

            await context.Response.WriteAsync("Missing or invalid API key.");

            return;
        }

        await _next(context);
    }
}
