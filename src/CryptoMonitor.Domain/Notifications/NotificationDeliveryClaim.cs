namespace CryptoMonitor.Domain.Notifications;

public sealed record NotificationDeliveryClaim
{
    public required Guid AlertId { get; init; }
    public required Guid ClaimToken { get; init; }
    public required DateTimeOffset ClaimedAtUtc { get; init; }
    public required DateTimeOffset ExpiresAtUtc { get; init; }
}
