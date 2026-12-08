using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;

namespace CryptoMonitor.Analysis.Indicators.Interfaces;

public interface IRelativeStrengthIndexCalculator
{
    RsiReading? Calculate(IReadOnlyList<MarketCandle> candles);
}
