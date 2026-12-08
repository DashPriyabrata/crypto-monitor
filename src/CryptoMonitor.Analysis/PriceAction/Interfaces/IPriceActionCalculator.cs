using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;

namespace CryptoMonitor.Analysis.PriceAction.Interfaces;

public interface IPriceActionCalculator
{
    IReadOnlyList<PriceActionReading> Calculate(IReadOnlyList<MarketCandle> candles);
}