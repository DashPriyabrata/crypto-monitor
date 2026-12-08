namespace CryptoMonitor.Domain.Notifications;

public sealed record DailyNotificationBudgetState
{
    public required DateOnly DateUtc { get; init; }

    public int OrdinaryNotificationsSent { get; init; }

    public int DailyLimit { get; init; } = 12;

    public DateTimeOffset LastUpdatedAtUtc { get; init; }
}