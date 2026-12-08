using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;

namespace CryptoMonitor.Analysis.Indicators.Interfaces;

public interface ISupportResistanceCalculator
{
    SupportResistanceReading Calculate(IReadOnlyList<MarketCandle> candles);
}
