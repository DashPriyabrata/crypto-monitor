using Azure;
using Azure.Data.Tables;

namespace CryptoMonitor.Infrastructure.Storage.Entities;

public sealed class MarketCandleEntity : TableStorageEntity
{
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
