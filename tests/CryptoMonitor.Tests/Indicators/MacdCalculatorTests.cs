using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Services;
using CryptoMonitor.Tests.Helpers;

namespace CryptoMonitor.Tests.Indicators;

public class MacdCalculatorTests
{
    private static IndicatorConfiguration TestConfiguration =>
        new()
        {
            MacdFastPeriod = 3,
            MacdSlowPeriod = 6,
            MacdSignalPeriod = 3
        };

    private static MacdCalculator CreateCalculator(IndicatorConfiguration? configuration = null)
    {
        return new MacdCalculator(configuration ?? TestConfiguration);
    }

    [Fact]
    public void Constructor_WithNullConfiguration_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new MacdCalculator(null!));
    }

    [Fact]
    public void Constructor_WithInvalidFastPeriod_ThrowsArgumentOutOfRangeException()
    {
        var configuration = new IndicatorConfiguration
        {
            MacdFastPeriod = 0,
            MacdSlowPeriod = 26,
            MacdSignalPeriod = 9
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => CreateCalculator(configuration));
    }

    [Fact]
    public void Constructor_WithSlowPeriodNotGreaterThanFastPeriod_ThrowsArgumentOutOfRangeException()
    {
        var configuration = new IndicatorConfiguration
        {
            MacdFastPeriod = 12,
            MacdSlowPeriod = 12,
            MacdSignalPeriod = 9
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => CreateCalculator(configuration));
    }

    [Fact]
    public void Constructor_WithInvalidSignalPeriod_ThrowsArgumentOutOfRangeException()
    {
        var configuration = new IndicatorConfiguration
        {
            MacdFastPeriod = 12,
            MacdSlowPeriod = 26,
            MacdSignalPeriod = 0
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => CreateCalculator(configuration));
    }

    [Fact]
    public void Calculate_WithInsufficientCandles_ReturnsNull()
    {
        var calculator = CreateCalculator();
        var candles = MarketCandleFactory.CreateCandles(5);

        var result = calculator.Calculate(candles);

        Assert.Null(result);
    }

    [Fact]
    public void Calculate_WithInsufficientSignalHistory_ReturnsNull()
    {
        var calculator = CreateCalculator();

        // Six candles are enough to start calculating MACD,
        // but not enough to calculate its three-period signal line.
        var candles = MarketCandleFactory.CreateCandles(6);

        var result = calculator.Calculate(candles);

        Assert.Null(result);
    }

    [Fact]
    public void Calculate_WithInvalidCandles_ThrowsArgumentException()
    {
        var calculator = CreateCalculator();
        var candles = MarketCandleFactory.CreateCandles(30).ToList();

        candles[5] = candles[5] with
        {
            High = 1m
        };

        Assert.Throws<ArgumentException>(() => calculator.Calculate(candles));
    }

    [Fact]
    public void Calculate_WithSufficientCandles_ReturnsMacdReading()
    {
        var calculator = CreateCalculator();
        var candles = MarketCandleFactory.CreateCandles(100);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);

        Assert.Equal(3, result.FastPeriod);
        Assert.Equal(6, result.SlowPeriod);
        Assert.Equal(3, result.SignalPeriod);
    }

    [Fact]
    public void Calculate_WithRisingPrices_ReturnsPositiveMacdLine()
    {
        var calculator = CreateCalculator();

        var candles = MarketCandleFactory.CreateCandles(100, i => 100m + i);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);
        Assert.True(result.MacdLine > 0);
    }

    [Fact]
    public void Calculate_WithFallingPrices_ReturnsNegativeMacdLine()
    {
        var calculator = CreateCalculator();

        var candles = MarketCandleFactory.CreateCandles(100, i => 200m - i);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);
        Assert.True(result.MacdLine < 0);
    }

    [Fact]
    public void Calculate_HistogramEqualsMacdLineMinusSignalLine()
    {
        var calculator = CreateCalculator();
        var candles = MarketCandleFactory.CreateCandles(100);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);

        var expectedHistogram = result.MacdLine - result.SignalLine;

        Assert.InRange(Math.Abs(result.Histogram - expectedHistogram), 0m, 0.0000001m);
    }

    [Fact]
    public void Calculate_WithMinimumSignalHistory_ReturnsMacdReading()
    {
        var calculator = CreateCalculator();
        var candles = MarketCandleFactory.CreateCandles(8);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);
    }
}
