using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Analysis.Signals.Interfaces;

public interface ISignalGenerator
{
    TradeSignal? Generate(MarketIndicatorSnapshot snapshot);
}