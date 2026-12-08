using CryptoMonitor.Analysis.Indicators.Interfaces;
using CryptoMonitor.Analysis.MarketData;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;
using FacioQuo.Stock.Indicators;

namespace CryptoMonitor.Analysis.Indicators.Services;

public sealed class ExponentialMovingAverageCalculator : IExponentialMovingAverageCalculator
{
    public EmaReading? Calculate(IReadOnlyList<MarketCandle> candles, int period)
    {
        ArgumentNullException.ThrowIfNull(candles);

        if (period <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(period), "EMA period must be greater than zero.");
        }

        if (candles.Count < period)
            return null;

        if (!CandleDataValidator.AreValid(candles))
        {
            throw new ArgumentException("Candle data is invalid or incorrectly ordered.", nameof(candles));
        }

        // Convert our domain candles into the library's Bar objects.
        var bars = candles.Select(candle => new Bar(
                Timestamp: candle.OpenTimeUtc.UtcDateTime,
                Open: candle.Open,
                High: candle.High,
                Low: candle.Low,
                Close: candle.Close,
                Volume: candle.Volume))
            .ToList();

        // Calculate the EMA series and take its latest value.
        var latestEma = bars.ToEma(period)[^1].Ema;

        if (latestEma is null)
            return null;

        return new EmaReading
        {
            Period = period,
            Value = (decimal)latestEma.Value
        };
    }
}
