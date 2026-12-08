using CryptoMonitor.Analysis.Indicators.Services;
using CryptoMonitor.Tests.Helpers;

namespace CryptoMonitor.Tests.Indicators;

public class ExponentialMovingAverageCalculatorTests
{
    private readonly ExponentialMovingAverageCalculator _calculator = new();

    [Fact]
    public void Calculate_WithInsufficientCandles_ReturnsNull()
    {
        var candles = Enumerable.Range(0, 4)
            .Select(i => MarketCandleFactory.CreateCandle(100 + i, i))
            .ToList();

        var result = _calculator.Calculate(candles, 5);

        Assert.Null(result);
    }

    [Fact]
    public void Calculate_WithInvalidPeriod_ThrowsException()
    {
        var candles = Enumerable.Range(0, 5)
            .Select(i => MarketCandleFactory.CreateCandle(100 + i, i))
            .ToList();

        Assert.Throws<ArgumentOutOfRangeException>(() => _calculator.Calculate(candles, 0));
    }

    [Fact]
    public void Calculate_WithConstantPrices_ReturnsSamePrice()
    {
        var candles = Enumerable.Range(0, 5)
            .Select(i => MarketCandleFactory.CreateCandle(100, i))
            .ToList();

        var result = _calculator.Calculate(candles, 5);

        Assert.NotNull(result);
        Assert.Equal(100m, result.Value);
    }

    [Fact]
    public void Calculate_WithPeriodCandles_ReturnsInitialSma()
    {
        var candles = Enumerable.Range(1, 5)
            .Select(i => MarketCandleFactory.CreateCandle(i * 10, i - 1))
            .ToList();

        var result = _calculator.Calculate(candles, 5);

        Assert.NotNull(result);
        Assert.Equal(30m, result.Value);
    }


    [Fact]
    public void Calculate_WithAdditionalCandle_AppliesEmaFormula()
    {
        decimal[] closingPrices = [10, 20, 30, 40];

        var candles = closingPrices
            .Select((price, index) => MarketCandleFactory.CreateCandle(price, index))
            .ToList();

        var result = _calculator.Calculate(candles, 3);

        Assert.NotNull(result);
        Assert.Equal(30m, result.Value);
    }
}
