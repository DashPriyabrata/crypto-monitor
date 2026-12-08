using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Evidence;

namespace CryptoMonitor.Domain.Trading;

public sealed record TradeSignal
{
    public required TradingPair Pair { get; init; }

    public required CandleInterval Interval { get; init; }

    public required SignalDirection Direction { get; init; }

    public required SignalStrength Strength { get; init; }

    public required DateTimeOffset GeneratedAtUtc { get; init; }

    public required decimal TriggerPrice { get; init; }

    public TradeSetup? Setup { get; init; }

    public IReadOnlyList<SignalEvidence> Evidence { get; init; } = [];
}