using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;

namespace CryptoMonitor.Analysis.Indicators.Interfaces;

public interface IVolumeCalculator
{
    VolumeReading? Calculate(IReadOnlyList<MarketCandle> candles);
}
