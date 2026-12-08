using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;

namespace CryptoMonitor.Analysis.Indicators.Interfaces;

public interface IAverageTrueRangeCalculator
{
    AtrReading? Calculate(IReadOnlyList<MarketCandle> candles);
}