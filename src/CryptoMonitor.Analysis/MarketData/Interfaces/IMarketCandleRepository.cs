using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.MarketData;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Analysis.MarketData.Interfaces;

public interface IMarketCandleRepository
{
    Task UpsertAsync(MarketCandle candle, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MarketCandle>> GetLatestAsync(TradingPair pair, CandleInterval interval, int count, CancellationToken cancellationToken = default);

    Task<DateTimeOffset?> GetLatestOpenTimeAsync(TradingPair pair, CandleInterval interval, CancellationToken cancellationToken = default);
}