using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Domain.Notifications;

public sealed record PairNotificationClaim
{
    public required TradingPair Pair { get; init; }

    public required Guid ClaimToken { get; init; }

    public required DateTimeOffset ClaimedAtUtc { get; init; }

    public required DateTimeOffset ExpiresAtUtc { get; init; }
}
