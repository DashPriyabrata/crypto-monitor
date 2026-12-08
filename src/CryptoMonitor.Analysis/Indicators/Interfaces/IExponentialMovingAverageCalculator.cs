using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;

namespace CryptoMonitor.Analysis.Indicators.Interfaces;

public interface IExponentialMovingAverageCalculator
{
    EmaReading? Calculate(IReadOnlyList<MarketCandle> candles, int period);
}
