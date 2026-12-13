using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Analysis.Alerts.Interfaces;

public interface ISignalPersistenceService
{
    Task<TradeSignal?> ProcessAsync(TradeSignal? signal, TradingPair pair, CandleInterval interval, DateTimeOffset evaluatedAtUtc,
        CancellationToken cancellationToken = default);
}