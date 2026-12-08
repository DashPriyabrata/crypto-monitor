using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Domain.Notifications;

public sealed record PairNotificationState
{
    public required TradingPair Pair { get; init; }

    public DateTimeOffset? LastOrdinaryNotificationAtUtc { get; init; }

    public DateTimeOffset? OrdinaryCooldownUntilUtc { get; init; }
}