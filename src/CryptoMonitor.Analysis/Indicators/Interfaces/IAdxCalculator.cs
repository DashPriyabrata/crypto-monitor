using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;

namespace CryptoMonitor.Analysis.Indicators.Interfaces;

public interface IAdxCalculator
{
    AdxReading? Calculate(IReadOnlyList<MarketCandle> candles);
}