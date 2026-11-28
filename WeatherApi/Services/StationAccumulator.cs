namespace WeatherApi.Services;

public sealed class StationAccumulator
{
    public decimal Min { get; private set; } = decimal.MaxValue;

    public decimal Max { get; private set; } = decimal.MinValue;

    public decimal Sum { get; private set; }

    public long Count { get; private set; }

    public void Add(decimal temperature)
    {
        Min = Math.Min(Min, temperature);
        Max = Math.Max(Max, temperature);

        Sum += temperature;
        Count++;
    }

    public decimal Mean => Count == 0
        ? 0
        : Sum / Count;
}
