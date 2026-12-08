using CryptoMonitor.Analysis.MarketData;
using CryptoMonitor.Analysis.PriceAction.Interfaces;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;

namespace CryptoMonitor.Analysis.PriceAction.Services;

public sealed class PriceActionCalculator : IPriceActionCalculator
{
    public IReadOnlyList<PriceActionReading> Calculate(IReadOnlyList<MarketCandle> candles)
    {
        ArgumentNullException.ThrowIfNull(candles);

        if (!CandleDataValidator.AreValid(candles))
        {
            throw new ArgumentException("Candle data contains invalid candles.", nameof(candles));
        }

        var patterns = new List<PriceActionReading>();

        for (var i = 0; i < candles.Count; i++)
        {
            var current = candles[i];

            // Patterns requiring two candles.
            if (i > 0)
            {
                var previous = candles[i - 1];

                if (IsBullishEngulfing(previous, current))
                {
                    patterns.Add(CreateReading(PriceActionPattern.BullishEngulfing, previous, current));
                }

                if (IsBearishEngulfing(previous, current))
                {
                    patterns.Add(CreateReading(PriceActionPattern.BearishEngulfing, previous, current));
                }
            }

            // Patterns requiring only the current candle.
            if (IsDoji(current))
            {
                patterns.Add(CreateReading(PriceActionPattern.Doji, current, current));
            }

            else if (IsHammer(current))
            {
                patterns.Add(CreateReading(PriceActionPattern.Hammer, current, current));
            }

            else if (IsShootingStar(current))
            {
                patterns.Add(CreateReading(PriceActionPattern.ShootingStar, current, current));
            }
        }

        return patterns;
    }

    private static bool IsBullishEngulfing(MarketCandle previous, MarketCandle current)
    {
        return previous.Close < previous.Open
            && current.Close > current.Open
            && current.Open <= previous.Close
            && current.Close >= previous.Open;
    }

    private static bool IsBearishEngulfing(MarketCandle previous, MarketCandle current)
    {
        return previous.Close > previous.Open
            && current.Close < current.Open
            && current.Open >= previous.Close
            && current.Close <= previous.Open;
    }

    private static bool IsHammer(MarketCandle candle)
    {
        var body = Math.Abs(candle.Close - candle.Open);
        var range = candle.High - candle.Low;

        if (body == 0 || range == 0)
            return false;

        var lowerShadow = Math.Min(candle.Open, candle.Close) - candle.Low;
        var upperShadow = candle.High - Math.Max(candle.Open, candle.Close);

        return lowerShadow >= body * 2m
            && upperShadow <= body * 0.5m
            && Math.Max(candle.Open, candle.Close) >= candle.Low + (range * 0.65m);
    }

    private static bool IsShootingStar(MarketCandle candle)
    {
        var body = Math.Abs(candle.Close - candle.Open);
        var range = candle.High - candle.Low;

        if (body == 0 || range == 0)
            return false;

        var lowerShadow = Math.Min(candle.Open, candle.Close) - candle.Low;
        var upperShadow = candle.High - Math.Max(candle.Open, candle.Close);

        return upperShadow >= body * 2m
            && lowerShadow <= body * 0.5m
            && Math.Min(candle.Open, candle.Close) <= candle.Low + (range * 0.35m);
    }

    private static bool IsDoji(MarketCandle candle)
    {
        var range = candle.High - candle.Low;

        if (range <= 0)
            return false;

        var body = Math.Abs(candle.Close - candle.Open);

        return body / range <= 0.10m;
    }

    private static PriceActionReading CreateReading(PriceActionPattern pattern, MarketCandle start, MarketCandle end)
    {
        return new PriceActionReading
        {
            Pattern = pattern,
            Interval = end.Interval,
            DetectedAtUtc = end.CloseTimeUtc,
            PatternStartTimeUtc = start.OpenTimeUtc,
            PatternEndTimeUtc = end.CloseTimeUtc
        };
    }
}
