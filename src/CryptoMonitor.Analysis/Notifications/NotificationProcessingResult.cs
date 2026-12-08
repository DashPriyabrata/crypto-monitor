namespace CryptoMonitor.Analysis.Notifications;

public sealed record NotificationProcessingResult
{
    public required NotificationProcessingStatus Status { get; init; }

    public required bool IsPriority { get; init; }

    public string? Reason { get; init; }

    public DateTimeOffset? DeliveredAtUtc { get; init; }

    public bool IsDelivered => Status == NotificationProcessingStatus.Delivered;
}
