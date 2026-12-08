using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Evidence;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Domain.Alerts;

public sealed record MarketAlert
{
    public required Guid Id { get; init; }

    public required TradingPair Pair { get; init; }

    public required CandleInterval Interval { get; init; }

    public required AlertType Type { get; init; }

    public required SignalStrength Strength { get; init; }

    public required AlertStatus Status { get; init; }

    public required DateTimeOffset GeneratedAtUtc { get; init; }

    public required decimal TriggerPrice { get; init; }

    public TradeSetup? Setup { get; init; }

    public IReadOnlyList<SignalEvidence> Evidence { get; init; } = [];

    public DateTimeOffset? ExpiresAtUtc { get; init; }
}