using CryptoMonitor.Domain.Enums;

namespace CryptoMonitor.Domain.Indicators;

public sealed record PriceActionReading
{
    public required PriceActionPattern Pattern { get; init; }

    public required CandleInterval Interval { get; init; }

    public required DateTimeOffset DetectedAtUtc { get; init; }

    public required DateTimeOffset PatternStartTimeUtc { get; init; }
    public required DateTimeOffset PatternEndTimeUtc { get; init; }
}