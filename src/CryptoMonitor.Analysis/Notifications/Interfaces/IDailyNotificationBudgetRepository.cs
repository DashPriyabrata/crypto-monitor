using CryptoMonitor.Domain.Notifications;

namespace CryptoMonitor.Analysis.Notifications.Interfaces;

public interface IDailyNotificationBudgetRepository
{
    Task<DailyNotificationBudgetState?> GetAsync(DateOnly dateUtc, CancellationToken cancellationToken = default);

    Task<DailyNotificationBudgetState?> TryConsumeAsync(
        DateOnly dateUtc,
        int dailyLimit,
        DateTimeOffset consumedAtUtc,
        CancellationToken cancellationToken = default);
}
