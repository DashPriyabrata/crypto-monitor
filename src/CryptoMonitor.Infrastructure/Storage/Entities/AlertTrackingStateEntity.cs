namespace CryptoMonitor.Infrastructure.Storage.Entities;

public sealed class AlertTrackingStateEntity : TableStorageEntity
{
    public string Type { get; set; } = string.Empty;

    public string? CurrentEpisodeId { get; set; }

    public string? CurrentAlertId { get; set; }

    public bool HasNotifiedCurrentEpisode { get; set; }

    public DateTimeOffset? EpisodeStartedAtUtc { get; set; }

    public DateTimeOffset LastEvaluatedAtUtc { get; set; }
}
