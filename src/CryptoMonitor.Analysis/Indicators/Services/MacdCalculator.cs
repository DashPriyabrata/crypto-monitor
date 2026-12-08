using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Interfaces;
using CryptoMonitor.Analysis.MarketData;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;
using FacioQuo.Stock.Indicators;

namespace CryptoMonitor.Analysis.Indicators.Services;

public sealed class MacdCalculator : IMacdCalculator
{
    private readonly int _fastPeriod;
    private readonly int _slowPeriod;
    private readonly int _signalPeriod;

    public MacdCalculator(IndicatorConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        if (configuration.MacdFastPeriod <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(configuration), "MACD fast period must be greater than zero.");
        }

        if (configuration.MacdSlowPeriod <= configuration.MacdFastPeriod)
        {
            throw new ArgumentOutOfRangeException(nameof(configuration), "MACD slow period must be greater than the fast period.");
        }

        if (configuration.MacdSignalPeriod <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(configuration), "MACD signal period must be greater than zero.");
        }

        _fastPeriod = configuration.MacdFastPeriod;
        _slowPeriod = configuration.MacdSlowPeriod;
        _signalPeriod = configuration.MacdSignalPeriod;
    }

    public MacdReading? Calculate(IReadOnlyList<MarketCandle> candles)
    {
        ArgumentNullException.ThrowIfNull(candles);

        if (candles.Count < _slowPeriod)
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

        var latestMacd = bars.ToMacd(_fastPeriod, _slowPeriod, _signalPeriod)[^1];

        if (latestMacd.Macd is null || latestMacd.Signal is null || latestMacd.Histogram is null)
        {
            return null;
        }

        return new MacdReading
        {
            FastPeriod = _fastPeriod,
            SlowPeriod = _slowPeriod,
            SignalPeriod = _signalPeriod,
            MacdLine = (decimal)latestMacd.Macd.Value,
            SignalLine = (decimal)latestMacd.Signal.Value,
            Histogram = (decimal)latestMacd.Histogram.Value
        };
    }
}
