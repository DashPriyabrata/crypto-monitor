using Azure;
using Azure.Data.Tables;

namespace CryptoMonitor.Infrastructure.Notifications.Entities;

public sealed class PairNotificationStateEntity : ITableEntity
{
    public string PartitionKey { get; set; } = string.Empty;
    public string RowKey { get; set; } = string.Empty;
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }

    public string BaseAsset { get; set; } = string.Empty;
    public string QuoteAsset { get; set; } = string.Empty;

    public DateTimeOffset? LastOrdinaryNotificationAtUtc { get; set; }
    public DateTimeOffset? OrdinaryCooldownUntilUtc { get; set; }
}
