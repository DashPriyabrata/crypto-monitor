namespace CryptoMonitor.Infrastructure.Storage;

public static class StorageTableNames
{
    public const string AlertTrackingStates = nameof(AlertTrackingStates);
    public const string PairNotificationStates = nameof(PairNotificationStates);
    public const string DailyNotificationBudgets = nameof(DailyNotificationBudgets);
    public const string NotificationDeliveryClaims = nameof(NotificationDeliveryClaims);
    public const string PairNotificationClaims = nameof(PairNotificationClaims);
    public const string MarketCandles = nameof(MarketCandles);
    public const string SignalCandidateStates = nameof(SignalCandidateStates);
}