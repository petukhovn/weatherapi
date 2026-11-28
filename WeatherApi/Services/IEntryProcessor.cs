namespace WeatherApi.Services
{
    public interface IEntryProcessor
    {
        Task ProcessEntry(StationEntry entry, Stream stream, CancellationToken cancellationToken);
    }
}
