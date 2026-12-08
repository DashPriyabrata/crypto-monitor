using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Interfaces;
using CryptoMonitor.Analysis.MarketData;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;
using FacioQuo.Stock.Indicators;

namespace CryptoMonitor.Analysis.Indicators.Services;

public sealed class RelativeStrengthIndexCalculator : IRelativeStrengthIndexCalculator
{
    private readonly int _period;

    public RelativeStrengthIndexCalculator(IndicatorConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        if (configuration.RsiPeriod <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(configuration), "RSI period must be greater than zero.");
        }

        _period = configuration.RsiPeriod;
    }

    public RsiReading? Calculate(IReadOnlyList<MarketCandle> candles)
    {
        ArgumentNullException.ThrowIfNull(candles);

        // RSI requires at least period + 1 closing prices.
        if (candles.Count < _period + 1)
            return null;

        if (!CandleDataValidator.AreValid(candles))
        {
            throw new ArgumentException("Candle data is invalid or incorrectly ordered.", nameof(candles));
        }

        var bars = candles
            .Select(candle => new Bar(
                Timestamp: candle.OpenTimeUtc.UtcDateTime,
                Open: candle.Open,
                High: candle.High,
                Low: candle.Low,
                Close: candle.Close,
                Volume: candle.Volume))
            .ToList();

        var latestRsi = bars.ToRsi(_period)[^1].Rsi;

        if (latestRsi is null)
        {
            var unchangedPrices = candles.All(candle => candle.Close == candles[0].Close);

            if (unchangedPrices)
            {
                return new RsiReading
                {
                    Period = _period,
                    Value = 50m
                };
            }

            return null;
        }

        return new RsiReading
        {
            Period = _period,
            Value = (decimal)latestRsi.Value
        };
    }
}
