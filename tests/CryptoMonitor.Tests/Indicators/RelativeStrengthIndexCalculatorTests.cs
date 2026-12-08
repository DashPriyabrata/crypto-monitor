using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Services;
using CryptoMonitor.Tests.Helpers;

namespace CryptoMonitor.Tests.Indicators;

public class RelativeStrengthIndexCalculatorTests
{
    private static RelativeStrengthIndexCalculator CreateCalculator()
    {
        return new RelativeStrengthIndexCalculator(new IndicatorConfiguration());
    }

    [Fact]
    public void Calculate_WithInsufficientCandles_ReturnsNull()
    {
        var candles = Enumerable.Range(0, 14)
            .Select(i => MarketCandleFactory.CreateCandle(100 + i, i))
            .ToList();

        var result = CreateCalculator().Calculate(candles);

        Assert.Null(result);
    }

    [Fact]
    public void Calculate_WithOnlyPriceIncreases_Returns100()
    {
        var candles = Enumerable.Range(0, 15)
            .Select(i => MarketCandleFactory.CreateCandle(100 + i, i))
            .ToList();

        var result = CreateCalculator().Calculate(candles);

        Assert.NotNull(result);
        Assert.Equal(100m, result.Value);
    }

    [Fact]
    public void Calculate_WithOnlyPriceDecreases_ReturnsZero()
    {
        var candles = Enumerable.Range(0, 15)
            .Select(i => MarketCandleFactory.CreateCandle(115 - i, i))
            .ToList();

        var result = CreateCalculator().Calculate(candles);

        Assert.NotNull(result);
        Assert.Equal(0m, result.Value);
    }

    [Fact]
    public void Calculate_WithUnchangedPrices_Returns50()
    {
        var candles = Enumerable.Range(0, 15)
            .Select(i => MarketCandleFactory.CreateCandle(100, i))
            .ToList();

        var result = CreateCalculator().Calculate(candles);

        Assert.NotNull(result);
        Assert.Equal(50m, result.Value);
    }


    [Fact]
    public void Calculate_WithMixedPriceMovements_ReturnsExpectedRsi()
    {
        decimal[] closingPrices =
        [
            100, 102, 101, 103, 102,
            104, 103, 105, 104, 106,
            105, 107, 106, 108, 107
        ];

        var candles = closingPrices
            .Select((price, index) => MarketCandleFactory.CreateCandle(price, index))
            .ToList();

        var result = CreateCalculator().Calculate(candles);

        Assert.NotNull(result);

        Assert.Equal(66.66666666666666666666666667m, result.Value, 10);
    }

}
