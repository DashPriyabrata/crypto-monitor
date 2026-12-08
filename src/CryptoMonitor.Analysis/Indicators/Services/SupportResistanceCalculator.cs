using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Interfaces;
using CryptoMonitor.Analysis.MarketData;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;
using FacioQuo.Stock.Indicators;

namespace CryptoMonitor.Analysis.Indicators.Services;

public sealed class SupportResistanceCalculator : ISupportResistanceCalculator
{
    private readonly IndicatorConfiguration _configuration;

    public SupportResistanceCalculator(IndicatorConfiguration configuration)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    public SupportResistanceReading Calculate(IReadOnlyList<MarketCandle> candles)
    {
        ArgumentNullException.ThrowIfNull(candles);

        if (!CandleDataValidator.AreValid(candles))
        {
            throw new ArgumentException("Candle data contains invalid candles.", nameof(candles));
        }

        var recentCandles = candles.TakeLast(_configuration.SupportResistanceLookback).ToList();

        if (recentCandles.Count < (_configuration.PivotStrength * 2) + 1)
        {
            return new SupportResistanceReading();
        }

        var bars = recentCandles
            .Select(candle => new Bar(
                Timestamp: candle.OpenTimeUtc.UtcDateTime,
                Open: candle.Open,
                High: candle.High,
                Low: candle.Low,
                Close: candle.Close,
                Volume: candle.Volume))
            .ToList();

        var pivots = bars.ToPivots(
            leftSpan: _configuration.PivotStrength,
            rightSpan: _configuration.PivotStrength,
            maxTrendPeriods: 20,
            endType: EndType.HighLow);

        var supports = pivots.Where(pivot => pivot.LowPoint.HasValue).Select(pivot => pivot.LowPoint!.Value);

        var resistances = pivots.Where(pivot => pivot.HighPoint.HasValue).Select(pivot => pivot.HighPoint!.Value);

        return new SupportResistanceReading
        {
            SupportLevels = GroupLevels(supports),
            ResistanceLevels = GroupLevels(resistances)
        };
    }

    private List<PriceLevel> GroupLevels(IEnumerable<decimal> pivotPrices)
    {
        var tolerance = _configuration.LevelTolerancePercent / 100m;

        var groups = new List<List<decimal>>();

        foreach (var price in pivotPrices.OrderBy(price => price))
        {
            var group = groups.FirstOrDefault(existing =>
            {
                var average = existing.Average();
                return Math.Abs(price - average) / average <= tolerance;
            });

            if (group is null)
            {
                groups.Add([price]);
            }
            else
            {
                group.Add(price);
            }
        }

        return [.. groups
            .Where(group => group.Count >= _configuration.MinimumLevelTouches)
            .Select(group => new PriceLevel
            {
                Price = group.Average(),
                TouchCount = group.Count
            })];
    }
}
