namespace CryptoMonitor.Analysis.Notifications;

public enum NotificationProcessingStatus
{
    Delivered,
    PolicyBlocked,
    DailyBudgetExhausted,
    PairNotificationClaimUnavailable,
    DeliveryClaimUnavailable,
    DeliveryFailed,
    DeliveryOutcomeUnknown,
    StateUpdateFailed,
}
