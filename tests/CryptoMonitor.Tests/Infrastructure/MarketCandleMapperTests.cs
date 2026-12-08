using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.MarketData;
using CryptoMonitor.Domain.Trading;
using CryptoMonitor.Infrastructure.Storage.Mappers;
using System.Globalization;

namespace CryptoMonitor.Tests.Infrastructure;

public class MarketCandleMapperTests
{
    private static MarketCandle CreateCandle()
    {
        return new MarketCandle
        {
            Pair = new TradingPair
            {
                BaseAsset = "DASH",
                QuoteAsset = "USDT"
            },
            Interval = CandleInterval.FourHours,
            OpenTimeUtc = new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero),
            CloseTimeUtc = new DateTimeOffset(2026, 12, 2, 11, 59, 59, 999, TimeSpan.Zero),
            Open = 125.12345678m,
            High = 128.98765432m,
            Low = 124.00000001m,
            Close = 127.50000000m,
            Volume = 12345.67890123m,
            QuoteAssetVolume = 1567890.12345678m,
            NumberOfTrades = 123456,
            TakerBuyBaseVolume = 6789.12345678m,
            TakerBuyQuoteVolume = 862345.67890123m
        };
    }

    [Fact]
    public void ToEntity_MapsAllPropertiesCorrectly()
    {
        // Arrange
        var candle = CreateCandle();

        // Act
        var entity = MarketCandleMapper.ToEntity(candle);

        // Assert
        Assert.Equal("DASHUSDT_4h", entity.PartitionKey);
        Assert.Equal((long.MaxValue - candle.OpenTimeUtc.ToUnixTimeMilliseconds()).ToString("D19", CultureInfo.InvariantCulture), entity.RowKey);

        Assert.Equal("DASH", entity.BaseAsset);
        Assert.Equal("USDT", entity.QuoteAsset);
        Assert.Equal("FourHours", entity.Interval);

        Assert.Equal(candle.OpenTimeUtc, entity.OpenTimeUtc);
        Assert.Equal(candle.CloseTimeUtc, entity.CloseTimeUtc);

        Assert.Equal("125.12345678", entity.Open);
        Assert.Equal("128.98765432", entity.High);
        Assert.Equal("124.00000001", entity.Low);
        Assert.Equal("127.50000000", entity.Close);
        Assert.Equal("12345.67890123", entity.Volume);

        Assert.Equal("1567890.12345678", entity.QuoteAssetVolume);
        Assert.Equal(123456, entity.NumberOfTrades);
        Assert.Equal("6789.12345678", entity.TakerBuyBaseVolume);
        Assert.Equal("862345.67890123", entity.TakerBuyQuoteVolume);
    }

    [Fact]
    public void ToDomain_MapsAllPropertiesCorrectly()
    {
        var original = CreateCandle();

        var entity = MarketCandleMapper.ToEntity(original);

        var result = MarketCandleMapper.ToDomain(entity);

        Assert.Equal(original, result);
    }

    [Fact]
    public void ToEntity_PreservesDecimalPrecision()
    {
        var candle = CreateCandle();

        var entity = MarketCandleMapper.ToEntity(candle);
        var result = MarketCandleMapper.ToDomain(entity);

        Assert.Equal(candle.Open, result.Open);
        Assert.Equal(candle.High, result.High);
        Assert.Equal(candle.Low, result.Low);
        Assert.Equal(candle.Close, result.Close);
        Assert.Equal(candle.Volume, result.Volume);
    }

    [Fact]
    public void ToEntity_HandlesNullOptionalFields()
    {
        var candle = CreateCandle() with
        {
            QuoteAssetVolume = null,
            NumberOfTrades = null,
            TakerBuyBaseVolume = null,
            TakerBuyQuoteVolume = null
        };

        var entity = MarketCandleMapper.ToEntity(candle);

        Assert.Null(entity.QuoteAssetVolume);
        Assert.Null(entity.NumberOfTrades);
        Assert.Null(entity.TakerBuyBaseVolume);
        Assert.Null(entity.TakerBuyQuoteVolume);

        var result = MarketCandleMapper.ToDomain(entity);

        Assert.Null(result.QuoteAssetVolume);
        Assert.Null(result.NumberOfTrades);
        Assert.Null(result.TakerBuyBaseVolume);
        Assert.Null(result.TakerBuyQuoteVolume);
    }

    [Fact]
    public void ToDomain_ThrowsForInvalidInterval()
    {
        var entity = MarketCandleMapper.ToEntity(CreateCandle());
        entity.Interval = "InvalidInterval";

        Assert.Throws<FormatException>(() => MarketCandleMapper.ToDomain(entity));
    }

    [Fact]
    public void ToEntity_ThrowsForNullCandle()
    {
        Assert.Throws<ArgumentNullException>(() => MarketCandleMapper.ToEntity(null!));
    }

    [Fact]
    public void ToDomain_ThrowsForNullEntity()
    {
        Assert.Throws<ArgumentNullException>(() => MarketCandleMapper.ToDomain(null!));
    }
}
