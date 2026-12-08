using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Domain.MarketData;

public sealed record MarketCandle
{
    public required TradingPair Pair { get; init; }
    public required CandleInterval Interval { get; init; }

    public required DateTimeOffset OpenTimeUtc { get; init; }
    public required DateTimeOffset CloseTimeUtc { get; init; }

    public required decimal Open { get; init; }
    public required decimal High { get; init; }
    public required decimal Low { get; init; }
    public required decimal Close { get; init; }

    public required decimal Volume { get; init; }

    // Additional Binance market data
    public decimal? QuoteAssetVolume { get; init; }
    public long? NumberOfTrades { get; init; }
    public decimal? TakerBuyBaseVolume { get; init; }
    public decimal? TakerBuyQuoteVolume { get; init; }
}

