using Azure;
using Azure.Data.Tables;

namespace CryptoMonitor.Infrastructure.Storage.Entities;

public sealed class AlertTrackingStateEntity : ITableEntity
{
    public string PartitionKey { get; set; } = string.Empty;

    public string RowKey { get; set; } = string.Empty;

    public DateTimeOffset? Timestamp { get; set; }

    public ETag ETag { get; set; }

    public string BaseAsset { get; set; } = string.Empty;

    public string QuoteAsset { get; set; } = string.Empty;

    public string Interval { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public string? CurrentEpisodeId { get; set; }

    public string? CurrentAlertId { get; set; }

    public bool HasNotifiedCurrentEpisode { get; set; }

    public DateTimeOffset? EpisodeStartedAtUtc { get; set; }

    public DateTimeOffset LastEvaluatedAtUtc { get; set; }
}
