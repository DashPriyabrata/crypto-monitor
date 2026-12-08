using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.MarketData;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Analysis.MarketData.Interfaces;

public interface IMarketDataSource
{
    Task<IReadOnlyList<MarketCandle>> GetCandlesAsync(
        TradingPair pair,
        CandleInterval interval,
        int limit,
        DateTimeOffset? startTimeUtc = null,
        DateTimeOffset? endTimeUtc = null,
        CancellationToken cancellationToken = default);
}