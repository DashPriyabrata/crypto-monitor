using CryptoMonitor.Analysis.Indicators.Services;
using CryptoMonitor.Tests.Helpers;

namespace CryptoMonitor.Tests.Indicators;

public class ObvCalculatorTests
{
    [Fact]
    public void Calculate_WithNullCandles_ThrowsArgumentNullException()
    {
        var calculator = new ObvCalculator();

        Assert.Throws<ArgumentNullException>(() => calculator.Calculate(null!));
    }

    [Fact]
    public void Calculate_WithInsufficientCandles_ReturnsNull()
    {
        var calculator = new ObvCalculator();
        var candles = MarketCandleFactory.CreateCandles(1);

        var result = calculator.Calculate(candles);

        Assert.Null(result);
    }

    [Fact]
    public void Calculate_WithInvalidCandles_ThrowsArgumentException()
    {
        var calculator = new ObvCalculator();

        var candles = MarketCandleFactory.CreateCandles(10).ToList();

        candles[5] = candles[5] with
        {
            Close = 0m
        };

        Assert.Throws<ArgumentException>(() => calculator.Calculate(candles));
    }

    [Fact]
    public void Calculate_WithSufficientCandles_ReturnsObvReading()
    {
        var calculator = new ObvCalculator();
        var candles = MarketCandleFactory.CreateCandles(10, index => 100m + index);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);
        Assert.True(result.Value > 0m);
    }

    [Fact]
    public void Calculate_WithRisingPrices_ReturnsPositiveObv()
    {
        var calculator = new ObvCalculator();

        var candles = MarketCandleFactory.CreateCandles(5, index => 100m + index);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);
        Assert.Equal(4010m, result.Value);
    }

    [Fact]
    public void Calculate_WithFallingPrices_ReturnsNegativeObv()
    {
        var calculator = new ObvCalculator();

        var candles = MarketCandleFactory.CreateCandles(5, index => 100m - index);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);
        Assert.Equal(-4010m, result.Value);
    }
}
