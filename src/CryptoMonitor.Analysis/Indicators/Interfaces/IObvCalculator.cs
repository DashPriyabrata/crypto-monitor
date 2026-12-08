using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;

namespace CryptoMonitor.Analysis.Indicators.Interfaces;

public interface IObvCalculator
{
    ObvReading? Calculate(IReadOnlyList<MarketCandle> candles);
}