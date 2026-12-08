using CryptoMonitor.Domain.Alerts;

namespace CryptoMonitor.Analysis.Notifications.Interfaces;

public interface INotificationMessageFormatter
{
    string Format(MarketAlert alert);
}