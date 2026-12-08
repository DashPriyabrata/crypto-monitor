namespace CryptoMonitor.Analysis.Notifications;

public sealed record NotificationPolicyResult
{
    public required bool IsAllowed { get; init; }

    public required bool IsPriority { get; init; }

    public string? Reason { get; init; }
}