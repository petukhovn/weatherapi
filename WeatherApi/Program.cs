using WeatherApi.Middleware;
using WeatherApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = null;
});

builder.Services.AddControllers();

builder.Services.AddSingleton<IMeasurementLineProcessor, MeasurementLineProcessor>();
builder.Services.AddSingleton<IEntryProcessor, EntryProcessor>();

var app = builder.Build();

app.UseMiddleware<ApiKeyMiddleware>();

app.MapControllers();

app.Run();