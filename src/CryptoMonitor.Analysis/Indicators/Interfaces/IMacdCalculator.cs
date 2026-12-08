using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;

namespace CryptoMonitor.Analysis.Indicators.Interfaces;

public interface IMacdCalculator
{
    MacdReading? Calculate(IReadOnlyList<MarketCandle> candles);
}
