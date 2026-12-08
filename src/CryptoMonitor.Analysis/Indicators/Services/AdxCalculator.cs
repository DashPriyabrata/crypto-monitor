using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Interfaces;
using CryptoMonitor.Analysis.MarketData;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;
using FacioQuo.Stock.Indicators;

namespace CryptoMonitor.Analysis.Indicators.Services;

public sealed class AdxCalculator : IAdxCalculator
{
    private readonly int _period;

    public AdxCalculator(IndicatorConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        if (configuration.AdxPeriod <= 0)
            throw new ArgumentOutOfRangeException(nameof(configuration), "ADX period must be greater than zero.");

        _period = configuration.AdxPeriod;
    }

    public AdxReading? Calculate(IReadOnlyList<MarketCandle> candles)
    {
        ArgumentNullException.ThrowIfNull(candles);

        if (candles.Count < _period * 2)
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

        var result = bars.ToAdx(_period)[^1];

        if (result.Adx is null || result.Pdi is null || result.Mdi is null)
        {
            return null;
        }

        return new AdxReading
        {
            Period = _period,
            Adx = (decimal)result.Adx.Value,
            PositiveDi = (decimal)result.Pdi.Value,
            NegativeDi = (decimal)result.Mdi.Value,
            Adxr = result.Adxr.HasValue ? (decimal)result.Adxr.Value : null
        };
    }
}
