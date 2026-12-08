using CryptoMonitor.Analysis.PriceAction.Services;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.MarketData;
using CryptoMonitor.Tests.Helpers;

namespace CryptoMonitor.Tests.PriceAction;

public class PriceActionCalculatorTests
{
    private readonly PriceActionCalculator _calculator = new();

    [Fact]
    public void Calculate_WithNullCandles_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _calculator.Calculate(null!));
    }

    [Fact]
    public void Calculate_WithInvalidCandles_ThrowsArgumentException()
    {
        var candles = new[]
        {
            CreateCandle(0, 10m, 11m, 9m, 10.5m) with
            {
                Close = 0m
            }
        };

        Assert.Throws<ArgumentException>(() => _calculator.Calculate(candles));
    }

    [Fact]
    public void Calculate_WithBullishEngulfing_DetectsPattern()
    {
        var candles = new[]
        {
            CreateCandle(0, 10m, 10.5m, 7.5m, 8m),
            CreateCandle(1, 7m, 12m, 6m, 11m)
        };

        var result = _calculator.Calculate(candles);

        var pattern = Assert.Single(result);
        Assert.Equal(PriceActionPattern.BullishEngulfing, pattern.Pattern);
        Assert.Equal(candles[0].OpenTimeUtc, pattern.PatternStartTimeUtc);
        Assert.Equal(candles[1].CloseTimeUtc, pattern.PatternEndTimeUtc);
    }

    [Fact]
    public void Calculate_WithBearishEngulfing_DetectsPattern()
    {
        var candles = new[]
        {
            CreateCandle(0, 8m, 10.5m, 7.5m, 10m),
            CreateCandle(1, 11m, 12m, 6m, 7m)
        };

        var result = _calculator.Calculate(candles);

        var pattern = Assert.Single(result);
        Assert.Equal(PriceActionPattern.BearishEngulfing, pattern.Pattern);
    }

    [Fact]
    public void Calculate_WithHammer_DetectsPattern()
    {
        var candles = new[]
        {
            CreateCandle(0, 10m, 10.7m, 8m, 10.5m)
        };

        var result = _calculator.Calculate(candles);

        var pattern = Assert.Single(result);
        Assert.Equal(PriceActionPattern.Hammer, pattern.Pattern);
    }

    [Fact]
    public void Calculate_WithShootingStar_DetectsPattern()
    {
        var candles = new[]
        {
            CreateCandle(0, 10.5m, 13m, 9.8m, 10m)
        };

        var result = _calculator.Calculate(candles);

        var pattern = Assert.Single(result);
        Assert.Equal(PriceActionPattern.ShootingStar, pattern.Pattern);
    }

    [Fact]
    public void Calculate_WithDoji_DetectsPattern()
    {
        var candles = new[]
        {
            CreateCandle(0, 10m, 11m, 9m, 10.1m)
        };

        var result = _calculator.Calculate(candles);

        var pattern = Assert.Single(result);
        Assert.Equal(PriceActionPattern.Doji, pattern.Pattern);
    }

    [Fact]
    public void Calculate_WithOrdinaryCandle_ReturnsNoPatterns()
    {
        var candles = new[]
        {
            CreateCandle(0, 10m, 11m, 9m, 10.5m)
        };

        var result = _calculator.Calculate(candles);

        Assert.Empty(result);
    }

    private static MarketCandle CreateCandle(int index, decimal open, decimal high, decimal low, decimal close)
    {
        var template = MarketCandleFactory.CreateCandles(1)[0];
        var openTime = DateTimeOffset.UnixEpoch.AddMinutes(index * 5);

        return template with
        {
            OpenTimeUtc = openTime,
            CloseTimeUtc = openTime.AddMinutes(5),
            Open = open,
            High = high,
            Low = low,
            Close = close
        };
    }
}
