using Azure;
using Azure.Data.Tables;

namespace CryptoMonitor.Infrastructure.Storage.Entities;

public sealed class MarketCandleEntity : ITableEntity
{
    public string PartitionKey { get; set; } = string.Empty;

    public string RowKey { get; set; } = string.Empty;

    public DateTimeOffset? Timestamp { get; set; }

    public ETag ETag { get; set; }

    public string BaseAsset { get; set; } = string.Empty;

    public string QuoteAsset { get; set; } = string.Empty;

    public string Interval { get; set; } = string.Empty;

    public DateTimeOffset OpenTimeUtc { get; set; }

    public DateTimeOffset CloseTimeUtc { get; set; }

    public string Open { get; set; } = string.Empty;

    public string High { get; set; } = string.Empty;

    public string Low { get; set; } = string.Empty;

    public string Close { get; set; } = string.Empty;

    public string Volume { get; set; } = string.Empty;

    public string? QuoteAssetVolume { get; set; }

    public long? NumberOfTrades { get; set; }

    public string? TakerBuyBaseVolume { get; set; }

    public string? TakerBuyQuoteVolume { get; set; }
}
