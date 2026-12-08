using CryptoMonitor.Domain.Alerts;

namespace CryptoMonitor.Analysis.Notifications.Interfaces;

public interface INotificationProcessingService
{
    Task<NotificationProcessingResult> ProcessAsync(
        MarketAlert alert,
        string message,
        DateTimeOffset evaluatedAtUtc,
        CancellationToken cancellationToken = default);
}
