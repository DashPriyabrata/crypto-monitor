using CryptoMonitor.Domain.MarketData;

namespace CryptoMonitor.Analysis.MarketData;

public static class CandleDataValidator
{
    public static bool IsValid(MarketCandle candle)
    {
        ArgumentNullException.ThrowIfNull(candle);

        return candle.Open > 0
            && candle.High > 0
            && candle.Low > 0
            && candle.Close > 0
            && candle.Volume >= 0
            && candle.High >= candle.Low
            && candle.High >= candle.Open
            && candle.High >= candle.Close
            && candle.Low <= candle.Open
            && candle.Low <= candle.Close
            && candle.CloseTimeUtc > candle.OpenTimeUtc;
    }

    public static bool AreValid(IReadOnlyList<MarketCandle> candles)
    {
        ArgumentNullException.ThrowIfNull(candles);

        if (candles.Count == 0)
            return false;

        for (var i = 0; i < candles.Count; i++)
        {
            if (!IsValid(candles[i]))
                return false;

            if (i > 0)
            {
                if (candles[i].Pair != candles[0].Pair)
                    return false;

                if (candles[i].Interval != candles[0].Interval)
                    return false;

                if (candles[i].OpenTimeUtc <= candles[i - 1].OpenTimeUtc)
                    return false;
            }
        }

        return true;
    }
}
