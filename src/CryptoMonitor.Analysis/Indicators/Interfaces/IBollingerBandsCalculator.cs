using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;

namespace CryptoMonitor.Analysis.Indicators.Interfaces;

public interface IBollingerBandsCalculator
{
    BollingerBandsReading? Calculate(IReadOnlyList<MarketCandle> candles);
}