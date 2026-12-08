using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Interfaces;
using CryptoMonitor.Analysis.MarketData;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;
using FacioQuo.Stock.Indicators;

namespace CryptoMonitor.Analysis.Indicators.Services;

public sealed class AverageTrueRangeCalculator : IAverageTrueRangeCalculator
{
    private readonly int _period;

    public AverageTrueRangeCalculator(IndicatorConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        if (configuration.AtrPeriod <= 0)
            throw new ArgumentOutOfRangeException(nameof(configuration), "ATR period must be greater than zero.");

        _period = configuration.AtrPeriod;
    }

    public AtrReading? Calculate(IReadOnlyList<MarketCandle> candles)
    {
        ArgumentNullException.ThrowIfNull(candles);

        if (candles.Count < _period + 1)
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

        var result = bars.ToAtr(_period)[^1];

        if (result.Tr is null || result.Atr is null || result.Atrp is null)
            return null;

        return new AtrReading
        {
            Period = _period,
            TrueRange = (decimal)result.Tr.Value,
            Atr = (decimal)result.Atr.Value,
            AtrPercent = (decimal)result.Atrp.Value
        };
    }
}