using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Interfaces;
using CryptoMonitor.Analysis.MarketData;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;
using FacioQuo.Stock.Indicators;

namespace CryptoMonitor.Analysis.Indicators.Services;

public sealed class BollingerBandsCalculator : IBollingerBandsCalculator
{
    private readonly int _period;
    private readonly double _standardDeviations;

    public BollingerBandsCalculator(IndicatorConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        if (configuration.BollingerBandsPeriod <= 0)
            throw new ArgumentOutOfRangeException(nameof(configuration), "BollingerBands period must be greater than zero.");

        if (configuration.BollingerBandsStandardDeviations <= 0)
            throw new ArgumentOutOfRangeException(nameof(configuration), "BollingerBandsStandardDeviations must be greater than zero.");

        _period = configuration.BollingerBandsPeriod;
        _standardDeviations = configuration.BollingerBandsStandardDeviations;
    }

    public BollingerBandsReading? Calculate(IReadOnlyList<MarketCandle> candles)
    {
        ArgumentNullException.ThrowIfNull(candles);

        if (candles.Count < _period)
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

        var result = bars.ToBollingerBands(_period, _standardDeviations)[^1];

        if (result.Sma is null || result.UpperBand is null || result.LowerBand is null || result.Width is null)
        {
            return null;
        }

        return new BollingerBandsReading
        {
            Period = _period,
            MiddleBand = (decimal)result.Sma.Value,
            UpperBand = (decimal)result.UpperBand.Value,
            LowerBand = (decimal)result.LowerBand.Value,
            Width = (decimal)result.Width.Value
        };
    }
}
