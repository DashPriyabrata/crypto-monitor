using CryptoMonitor.Domain.Enums;

namespace CryptoMonitor.Domain.Indicators;

public sealed record MarketTrendReading
{
    public required CandleInterval Interval { get; init; }

    public required TrendDirection Direction { get; init; }

    public required SignalStrength Strength { get; init; }

    public required DateTimeOffset EvaluatedAtUtc { get; init; }
}