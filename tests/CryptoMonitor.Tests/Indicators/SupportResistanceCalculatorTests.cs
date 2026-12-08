using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Services;
using CryptoMonitor.Tests.Helpers;

namespace CryptoMonitor.Tests.Indicators;

public class SupportResistanceCalculatorTests
{
    [Fact]
    public void Calculate_WithNullCandles_ThrowsArgumentNullException()
    {
        var calculator = CreateCalculator();

        Assert.Throws<ArgumentNullException>(() => calculator.Calculate(null!));
    }

    [Fact]
    public void Calculate_WithInvalidCandles_ThrowsArgumentException()
    {
        var calculator = CreateCalculator();

        var candles = MarketCandleFactory.CreateCandles(20).ToList();
        candles[5] = candles[5] with { Close = 0m };

        Assert.Throws<ArgumentException>(() => calculator.Calculate(candles));
    }

    [Fact]
    public void Calculate_WithInsufficientCandles_ReturnsEmptyLevels()
    {
        var calculator = CreateCalculator();

        var candles = MarketCandleFactory.CreateCandles(6);

        var result = calculator.Calculate(candles);

        Assert.Empty(result.SupportLevels);
        Assert.Empty(result.ResistanceLevels);
    }

    private static SupportResistanceCalculator CreateCalculator()
    {
        var configuration = new IndicatorConfiguration
        {
            SupportResistanceLookback = 100,
            PivotStrength = 3,
            LevelTolerancePercent = 0.5m,
            MinimumLevelTouches = 2
        };

        return new SupportResistanceCalculator(configuration);
    }

    #region Actual detection and grouping logic test.
    [Fact]
    public void Calculate_WithRepeatedSwingPoints_ReturnsGroupedSupportAndResistance()
    {
        var configuration = new IndicatorConfiguration
        {
            SupportResistanceLookback = 100,
            PivotStrength = 2,
            LevelTolerancePercent = 0.5m,
            MinimumLevelTouches = 2
        };

        var calculator = new SupportResistanceCalculator(configuration);

        decimal[] prices =
        [
            100m, 101m, 102m, 103m, 102m, 101m,
            100m, 101m, 102m, 103m, 102m, 101m,
            100m, 101m, 102m, 103m, 102m, 101m,
            100m, 101m, 102m, 103m, 102m, 101m,
            100m, 101m, 102m
        ];

        var candles = MarketCandleFactory.CreateCandles(prices.Length, index => prices[index]);
        var result = calculator.Calculate(candles);

        Assert.NotEmpty(result.SupportLevels);
        Assert.NotEmpty(result.ResistanceLevels);

        Assert.Contains(result.SupportLevels, level => level.TouchCount >= 2);
        Assert.Contains(result.ResistanceLevels, level => level.TouchCount >= 2);
    }
    #endregion
}
