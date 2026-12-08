using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Services;
using CryptoMonitor.Analysis.MarketTrend.Services;
using CryptoMonitor.Analysis.PriceAction.Services;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Tests.Helpers;

namespace CryptoMonitor.Tests.Indicators;

public class MarketIndicatorCalculatorTests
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

        var candles = MarketCandleFactory.CreateCandles(300).ToList();

        candles[5] = candles[5] with
        {
            Close = 0m
        };

        Assert.Throws<ArgumentException>(() => calculator.Calculate(candles));
    }

    [Fact]
    public void Calculate_WithSufficientCandles_ReturnsCompleteSnapshot()
    {
        var calculator = CreateCalculator();
        var candles = MarketCandleFactory.CreateCandles(300);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);

        Assert.Equal(candles[^1].Pair, result.Pair);
        Assert.Equal(candles[^1].Interval, result.Interval);
        Assert.Equal(candles[^1].CloseTimeUtc, result.CandleCloseTimeUtc);

        Assert.Equal(3, result.Emas.Count);
        Assert.Contains(result.Emas, ema => ema.Period == 20);
        Assert.Contains(result.Emas, ema => ema.Period == 50);
        Assert.Contains(result.Emas, ema => ema.Period == 200);

        Assert.NotNull(result.Rsi);
        Assert.NotNull(result.Macd);
        Assert.NotNull(result.Volume);
        Assert.NotNull(result.Atr);
        Assert.NotNull(result.Adx);
        Assert.NotNull(result.Obv);
        Assert.NotNull(result.BollingerBands);
        Assert.NotNull(result.SupportResistance);
        Assert.NotNull(result.PriceActions);
        Assert.NotNull(result.MarketTrend);
    }

    [Fact]
    public void Calculate_WithInsufficientHistory_ReturnsPartialSnapshot()
    {
        var calculator = CreateCalculator();
        var candles = MarketCandleFactory.CreateCandles(20);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);

        Assert.Single(result.Emas);
        Assert.Equal(20, result.Emas[0].Period);

        Assert.NotNull(result.Rsi);
        Assert.Null(result.Macd);
        Assert.Null(result.Volume);
        Assert.NotNull(result.Atr);
        Assert.Null(result.Adx);
        Assert.NotNull(result.Obv);
        Assert.NotNull(result.BollingerBands);
        Assert.NotNull(result.SupportResistance);
        Assert.NotNull(result.PriceActions);
        Assert.NotNull(result.MarketTrend);

        Assert.Equal(TrendDirection.Unknown, result.MarketTrend?.Direction);
        Assert.Equal(SignalStrength.Weak, result.MarketTrend?.Strength);
    }

    private static MarketIndicatorCalculator CreateCalculator()
    {
        var configuration = new IndicatorConfiguration();

        return new MarketIndicatorCalculator(
            new ExponentialMovingAverageCalculator(),
            new RelativeStrengthIndexCalculator(configuration),
            new MacdCalculator(configuration),
            new VolumeCalculator(configuration),
            new AverageTrueRangeCalculator(configuration),
            new AdxCalculator(configuration),
            new ObvCalculator(),
            new BollingerBandsCalculator(configuration),
            new SupportResistanceCalculator(configuration),
            new PriceActionCalculator(),
            new MarketTrendCalculator(),
            configuration);
    }
}
