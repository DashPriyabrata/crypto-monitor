namespace CryptoMonitor.Analysis.Notifications;

public sealed class NotificationOptions
{
    public const string SectionName = "NotificationOptions";

    public int DailyOrdinaryLimit { get; set; } = 12;

    public int OrdinaryCooldownMinutes { get; set; } = 30;

    public int DeliveryClaimLeaseMinutes { get; set; } = 2;

    public int PairNotificationLeaseMinutes { get; set; } = 3;
}
