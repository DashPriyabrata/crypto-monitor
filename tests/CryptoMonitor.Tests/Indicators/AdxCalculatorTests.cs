using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Services;
using CryptoMonitor.Tests.Helpers;

namespace CryptoMonitor.Tests.Indicators;

public class AdxCalculatorTests
{
    [Fact]
    public void Constructor_WithNullConfiguration_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AdxCalculator(null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithInvalidPeriod_ThrowsArgumentOutOfRangeException(
        int period)
    {
        var configuration = new IndicatorConfiguration
        {
            AdxPeriod = period
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => new AdxCalculator(configuration));
    }

    [Fact]
    public void Calculate_WithNullCandles_ThrowsArgumentNullException()
    {
        var calculator = CreateCalculator();

        Assert.Throws<ArgumentNullException>(() => calculator.Calculate(null!));
    }

    [Fact]
    public void Calculate_WithInsufficientCandles_ReturnsNull()
    {
        var calculator = CreateCalculator();
        var candles = MarketCandleFactory.CreateCandles(27);

        var result = calculator.Calculate(candles);

        Assert.Null(result);
    }

    [Fact]
    public void Calculate_WithInvalidCandles_ThrowsArgumentException()
    {
        var calculator = CreateCalculator();

        var candles = MarketCandleFactory.CreateCandles(40).ToList();

        candles[5] = candles[5] with
        {
            Close = 0m
        };

        Assert.Throws<ArgumentException>(() => calculator.Calculate(candles));
    }

    [Fact]
    public void Calculate_WithSufficientCandles_ReturnsAdxReading()
    {
        var calculator = CreateCalculator();
        var candles = MarketCandleFactory.CreateCandles(50);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);
        Assert.Equal(14, result.Period);

        Assert.NotNull(result.Adx);
        Assert.NotNull(result.PositiveDi);
        Assert.NotNull(result.NegativeDi);

        Assert.True(result.Adx >= 0m);
        Assert.True(result.Adx <= 100m);
        Assert.True(result.PositiveDi >= 0m);
        Assert.True(result.NegativeDi >= 0m);
    }

    [Fact]
    public void Calculate_WithMinimumRequiredCandles_ReturnsAdxReading()
    {
        var calculator = CreateCalculator();
        var candles = MarketCandleFactory.CreateCandles(28);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);
    }

    private static AdxCalculator CreateCalculator()
    {
        return new AdxCalculator(new IndicatorConfiguration());
    }
}
