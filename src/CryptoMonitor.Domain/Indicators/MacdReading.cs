namespace CryptoMonitor.Domain.Indicators;

public sealed record MacdReading
{
    public required int FastPeriod { get; init; }

    public required int SlowPeriod { get; init; }

    public required int SignalPeriod { get; init; }

    public required decimal MacdLine { get; init; }

    public required decimal SignalLine { get; init; }

    public required decimal Histogram { get; init; }
}