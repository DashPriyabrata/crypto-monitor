namespace CryptoMonitor.Analysis.Notifications.Interfaces;

public interface ITelegramNotificationSender
{
    Task SendAsync(string message, CancellationToken cancellationToken = default);
}
