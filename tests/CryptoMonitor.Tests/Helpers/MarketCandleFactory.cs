using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.MarketData;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Tests.Helpers
{
    internal static class MarketCandleFactory
    {
        internal static MarketCandle CreateCandle(decimal close, int index)
        {
            return new MarketCandle
            {
                Pair = new TradingPair
            {
                    BaseAsset = "DASH",
                    QuoteAsset = "USDT"
                },
                Interval = CandleInterval.FourHours,
                OpenTimeUtc = DateTimeOffset.UnixEpoch.AddHours(index * 4),
                CloseTimeUtc = DateTimeOffset.UnixEpoch.AddHours((index + 1) * 4),
                Open = close,
                High = close,
                Low = close,
                Close = close,
                Volume = 100
            };
        }

        internal static List<MarketCandle> CreateCandles(int count, Func<int, decimal>? closeFactory = null)
        {
            var candles = new List<MarketCandle>();

            var startTime = DateTimeOffset.UnixEpoch;

            for (var i = 0; i < count; i++)
            {
                var close = closeFactory is null
                    ? 100m + (i * 0.2m) + ((i % 5) * 0.7m)
                    : closeFactory(i);

                var open = close - 0.1m;

                candles.Add(new MarketCandle
                {
                    Pair = new TradingPair
                    {
                        BaseAsset = "DASH",
                        QuoteAsset = "USDT"
                    },
                    Interval = CandleInterval.FiveMinutes,
                    OpenTimeUtc = startTime.AddMinutes(i * 5),
                    CloseTimeUtc = startTime.AddMinutes((i + 1) * 5),
                    Open = open,
                    High = close + 1m,
                    Low = open - 1m,
                    Close = close,
                    Volume = 1000m + i
                });
            }

            return candles;
        }
    }
}
