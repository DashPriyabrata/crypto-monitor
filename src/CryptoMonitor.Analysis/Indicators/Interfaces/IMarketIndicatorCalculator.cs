using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;

namespace CryptoMonitor.Analysis.Indicators.Interfaces;

public interface IMarketIndicatorCalculator
{
    MarketIndicatorSnapshot Calculate(IReadOnlyList<MarketCandle> candles);
}