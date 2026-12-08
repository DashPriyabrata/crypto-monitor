using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Notifications;

namespace CryptoMonitor.Analysis.Notifications.Interfaces;

public interface INotificationPolicy
{
    NotificationPolicyResult Evaluate(
        MarketAlert alert,
        PairNotificationState? pairState,
        DailyNotificationBudgetState? dailyBudgetState,
        DateTimeOffset evaluatedAtUtc);
}