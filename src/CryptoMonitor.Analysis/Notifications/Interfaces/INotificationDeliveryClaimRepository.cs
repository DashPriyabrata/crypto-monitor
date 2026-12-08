using CryptoMonitor.Domain.Notifications;

namespace CryptoMonitor.Analysis.Notifications.Interfaces;

public interface INotificationDeliveryClaimRepository
{
    Task<NotificationDeliveryClaim?> TryClaimAsync(
        Guid alertId,
        DateTimeOffset claimedAtUtc,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken = default);

    Task<bool> MarkDeliveredAsync(NotificationDeliveryClaim claim, DateTimeOffset deliveredAtUtc, CancellationToken cancellationToken = default);

    Task ReleaseAsync(NotificationDeliveryClaim claim, CancellationToken cancellationToken = default);
}
