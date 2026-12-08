using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Interfaces;
using CryptoMonitor.Analysis.MarketData;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;
using FacioQuo.Stock.Indicators;

namespace CryptoMonitor.Analysis.Indicators.Services;

public sealed class VolumeCalculator : IVolumeCalculator
{
    private readonly int _period;

    public VolumeCalculator(IndicatorConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        if (configuration.VolumeAveragePeriod <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(configuration), "Volume average period must be greater than zero.");
        }

        _period = configuration.VolumeAveragePeriod;
    }

    public VolumeReading? Calculate(IReadOnlyList<MarketCandle> candles)
    {
        ArgumentNullException.ThrowIfNull(candles);

        // Need the previous period candles plus the current candle.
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

        // Calculate SMA using volume instead of closing prices.
        var volumeSma = bars.Use(CandlePart.Volume).ToSma(_period);

        // Exclude the latest candle from the average.
        var previousAverageVolume = volumeSma[^2].Sma;

        if (previousAverageVolume is null)
            return null;

        return new VolumeReading
        {
            Period = _period,
            CurrentVolume = candles[^1].Volume,
            AverageVolume = (decimal)previousAverageVolume.Value
        };
    }
}
