using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Services;
using CryptoMonitor.Tests.Helpers;

namespace CryptoMonitor.Tests.Indicators;

public class AverageTrueRangeCalculatorTests
{
    [Fact]
    public void Constructor_WithNullConfiguration_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AverageTrueRangeCalculator(null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithInvalidPeriod_ThrowsArgumentOutOfRangeException(int period)
    {
        var configuration = new IndicatorConfiguration
        {
            AtrPeriod = period
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => new AverageTrueRangeCalculator(configuration));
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
        var candles = MarketCandleFactory.CreateCandles(14);

        var result = calculator.Calculate(candles);

        Assert.Null(result);
    }

    [Fact]
    public void Calculate_WithInvalidCandles_ThrowsArgumentException()
    {
        var calculator = CreateCalculator();

        var candles = MarketCandleFactory.CreateCandles(20).ToList();

        candles[5] = candles[5] with
        {
            High = candles[5].Low - 1m
        };

        Assert.Throws<ArgumentException>(() => calculator.Calculate(candles));
    }

    [Fact]
    public void Calculate_WithSufficientCandles_ReturnsAtrReading()
    {
        var calculator = CreateCalculator();
        var candles = MarketCandleFactory.CreateCandles(30);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);
        Assert.Equal(14, result.Period);

        Assert.True(result.TrueRange.HasValue);
        Assert.True(result.Atr.HasValue);
        Assert.True(result.AtrPercent.HasValue);

        Assert.True(result.TrueRange.Value > 0);
        Assert.True(result.Atr.Value > 0);
        Assert.True(result.AtrPercent.Value > 0);
    }

    private static AverageTrueRangeCalculator CreateCalculator()
    {
        return new AverageTrueRangeCalculator(
            new IndicatorConfiguration());
    }
}
