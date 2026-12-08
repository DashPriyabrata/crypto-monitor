using CryptoMonitor.Analysis.Indicators.Interfaces;
using CryptoMonitor.Analysis.MarketData;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;
using FacioQuo.Stock.Indicators;

namespace CryptoMonitor.Analysis.Indicators.Services;

public sealed class ObvCalculator : IObvCalculator
{
    public ObvReading? Calculate(IReadOnlyList<MarketCandle> candles)
    {
        ArgumentNullException.ThrowIfNull(candles);

        if (candles.Count < 2)
            return null;

        if (!CandleDataValidator.AreValid(candles))
        {
            throw new ArgumentException("Candle data contains invalid candles.", nameof(candles));
        }

        var bars = candles.Select(candle => new Bar(
            Timestamp: candle.OpenTimeUtc.UtcDateTime,
            Open: candle.Open,
            High: candle.High,
            Low: candle.Low,
            Close: candle.Close,
            Volume: candle.Volume)).ToList();

        var result = bars.ToObv()[^1];

        return new ObvReading
        {
            Value = (decimal)result.Obv
        };
    }
}