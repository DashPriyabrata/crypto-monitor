using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.MarketData;
using CryptoMonitor.Domain.Trading;
using CryptoMonitor.Infrastructure.Storage.Entities;
using System.Globalization;

namespace CryptoMonitor.Infrastructure.Storage.Mappers;

public static class MarketCandleMapper
{
    public static MarketCandleEntity ToEntity(MarketCandle candle)
    {
        ArgumentNullException.ThrowIfNull(candle);

        var openTimeUtc = candle.OpenTimeUtc.ToUniversalTime();

        return new MarketCandleEntity
        {
            PartitionKey = $"{candle.Pair.Symbol}_{GetIntervalKey(candle.Interval)}",

            RowKey = (long.MaxValue - openTimeUtc.ToUnixTimeMilliseconds()).ToString("D19", CultureInfo.InvariantCulture),

            BaseAsset = candle.Pair.BaseAsset,
            QuoteAsset = candle.Pair.QuoteAsset,
            Interval = candle.Interval.ToString(),

            OpenTimeUtc = openTimeUtc,
            CloseTimeUtc = candle.CloseTimeUtc.ToUniversalTime(),

            Open = FormatDecimal(candle.Open),
            High = FormatDecimal(candle.High),
            Low = FormatDecimal(candle.Low),
            Close = FormatDecimal(candle.Close),
            Volume = FormatDecimal(candle.Volume),

            QuoteAssetVolume = FormatOptionalDecimal(candle.QuoteAssetVolume),
            NumberOfTrades = candle.NumberOfTrades,
            TakerBuyBaseVolume = FormatOptionalDecimal(candle.TakerBuyBaseVolume),
            TakerBuyQuoteVolume = FormatOptionalDecimal(candle.TakerBuyQuoteVolume)
        };
    }

    public static MarketCandle ToDomain(MarketCandleEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        if (!Enum.TryParse<CandleInterval>(entity.Interval, ignoreCase: false, out var interval))
        {
            throw new FormatException($"Invalid candle interval '{entity.Interval}'.");
        }

        return new MarketCandle
        {
            Pair = new TradingPair
            {
                BaseAsset = entity.BaseAsset,
                QuoteAsset = entity.QuoteAsset
            },

            Interval = interval,

            OpenTimeUtc = entity.OpenTimeUtc,
            CloseTimeUtc = entity.CloseTimeUtc,

            Open = ParseDecimal(entity.Open),
            High = ParseDecimal(entity.High),
            Low = ParseDecimal(entity.Low),
            Close = ParseDecimal(entity.Close),
            Volume = ParseDecimal(entity.Volume),

            QuoteAssetVolume = ParseOptionalDecimal(entity.QuoteAssetVolume),
            NumberOfTrades = entity.NumberOfTrades,
            TakerBuyBaseVolume = ParseOptionalDecimal(entity.TakerBuyBaseVolume),
            TakerBuyQuoteVolume = ParseOptionalDecimal(entity.TakerBuyQuoteVolume)
        };
    }

    private static string GetIntervalKey(CandleInterval interval)
    {
        return interval switch
        {
            CandleInterval.FiveMinutes => "5m",
            CandleInterval.FifteenMinutes => "15m",
            CandleInterval.OneHour => "1h",
            CandleInterval.FourHours => "4h",
            CandleInterval.OneDay => "1d",
            _ => throw new ArgumentOutOfRangeException(nameof(interval), interval, "Unsupported candle interval.")
        };
    }

    private static string FormatDecimal(decimal value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    private static string? FormatOptionalDecimal(decimal? value)
    {
        return value?.ToString(CultureInfo.InvariantCulture);
    }

    private static decimal ParseDecimal(string value)
    {
        return decimal.Parse(value, NumberStyles.Number, CultureInfo.InvariantCulture);
    }

    private static decimal? ParseOptionalDecimal(string? value)
    {
        return value is null ? null : ParseDecimal(value);
    }
}
