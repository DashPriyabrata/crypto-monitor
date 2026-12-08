using CryptoMonitor.Domain.Notifications;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Analysis.Notifications.Interfaces;

public interface IPairNotificationClaimRepository
{
    Task<PairNotificationClaim?> TryClaimAsync(
        TradingPair pair,
        DateTimeOffset claimedAtUtc,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken = default);

    Task ReleaseAsync(PairNotificationClaim claim, CancellationToken cancellationToken = default);
}
