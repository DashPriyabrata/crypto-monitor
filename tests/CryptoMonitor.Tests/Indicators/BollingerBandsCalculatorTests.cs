using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Services;
using CryptoMonitor.Tests.Helpers;

namespace CryptoMonitor.Tests.Indicators;

public class BollingerBandsCalculatorTests
{
    [Fact]
    public void Constructor_WithNullConfiguration_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new BollingerBandsCalculator(null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithInvalidPeriod_ThrowsArgumentOutOfRangeException(
        int period)
    {
        var configuration = new IndicatorConfiguration
        {
            BollingerBandsPeriod = period
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => new BollingerBandsCalculator(configuration));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithInvalidStandardDeviations_ThrowsArgumentOutOfRangeException(
        double standardDeviations)
    {
        var configuration = new IndicatorConfiguration
        {
            BollingerBandsStandardDeviations = standardDeviations
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => new BollingerBandsCalculator(configuration));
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
        var candles = MarketCandleFactory.CreateCandles(19);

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
            Close = 0m
        };

        Assert.Throws<ArgumentException>(() => calculator.Calculate(candles));
    }

    [Fact]
    public void Calculate_WithSufficientCandles_ReturnsBollingerBandsReading()
    {
        var calculator = CreateCalculator();
        var candles = MarketCandleFactory.CreateCandles(30);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);
        Assert.Equal(20, result.Period);

        Assert.NotNull(result.MiddleBand);
        Assert.NotNull(result.UpperBand);
        Assert.NotNull(result.LowerBand);
        Assert.NotNull(result.Width);

        Assert.True(result.UpperBand > result.MiddleBand);
        Assert.True(result.MiddleBand > result.LowerBand);
        Assert.True(result.Width >= 0m);
    }

    private static BollingerBandsCalculator CreateCalculator()
    {
        return new BollingerBandsCalculator(new IndicatorConfiguration());
    }
}
