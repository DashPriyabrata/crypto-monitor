using CryptoMonitor.Domain.Indicators;

namespace CryptoMonitor.Analysis.MarketTrend.Interfaces;

public interface IMarketTrendCalculator
{
    MarketTrendReading Calculate(MarketIndicatorSnapshot snapshot);
}