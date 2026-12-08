using CryptoMonitor.Analysis.MarketTrend.Interfaces;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Indicators;

namespace CryptoMonitor.Analysis.MarketTrend.Services;

public sealed class MarketTrendCalculator : IMarketTrendCalculator
{
    private const int FastEmaPeriod = 20;
    private const int MediumEmaPeriod = 50;
    private const int SlowEmaPeriod = 200;

    private const decimal WeakAdxThreshold = 20m;
    private const decimal StrongAdxThreshold = 25m;

    public MarketTrendReading Calculate(MarketIndicatorSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var direction = CalculateDirection(snapshot.Emas);
        var strength = CalculateStrength(snapshot.Adx);

        return new MarketTrendReading
        {
            Interval = snapshot.Interval,
            Direction = direction,
            Strength = strength,
            EvaluatedAtUtc = snapshot.CandleCloseTimeUtc
        };
    }

    private static TrendDirection CalculateDirection(IReadOnlyList<EmaReading> emas)
    {
        var fastEma = emas.FirstOrDefault(ema => ema.Period == FastEmaPeriod);

        var mediumEma = emas.FirstOrDefault(ema => ema.Period == MediumEmaPeriod);

        var slowEma = emas.FirstOrDefault(ema => ema.Period == SlowEmaPeriod);

        if (fastEma is null || mediumEma is null || slowEma is null)
        {
            return TrendDirection.Unknown;
        }

        if (fastEma.Value > mediumEma.Value && mediumEma.Value > slowEma.Value)
        {
            return TrendDirection.Bullish;
        }

        if (fastEma.Value < mediumEma.Value && mediumEma.Value < slowEma.Value)
        {
            return TrendDirection.Bearish;
        }

        return TrendDirection.Sideways;
    }

    private static SignalStrength CalculateStrength(AdxReading? adx)
    {
        if (adx?.Adx is null || adx.Adx < WeakAdxThreshold)
        {
            return SignalStrength.Weak;
        }

        if (adx.Adx < StrongAdxThreshold)
        {
            return SignalStrength.Moderate;
        }

        return SignalStrength.Strong;
    }
}
