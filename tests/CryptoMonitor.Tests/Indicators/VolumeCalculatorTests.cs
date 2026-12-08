using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Services;
using CryptoMonitor.Tests.Helpers;

namespace CryptoMonitor.Tests.Indicators;

public class VolumeCalculatorTests
{
    private static IndicatorConfiguration TestConfiguration =>
        new()
        {
            VolumeAveragePeriod = 3
        };

    private static VolumeCalculator CreateCalculator(IndicatorConfiguration? configuration = null)
    {
        return new VolumeCalculator(configuration ?? TestConfiguration);
    }

    [Fact]
    public void Constructor_WithNullConfiguration_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new VolumeCalculator(null!));
    }

    [Fact]
    public void Constructor_WithInvalidPeriod_ThrowsArgumentOutOfRangeException()
    {
        var configuration = new IndicatorConfiguration
        {
            VolumeAveragePeriod = 0
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => CreateCalculator(configuration));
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
        var candles = MarketCandleFactory.CreateCandles(3);

        var result = calculator.Calculate(candles);

        Assert.Null(result);
    }

    [Fact]
    public void Calculate_WithInvalidCandles_ThrowsArgumentException()
    {
        var calculator = CreateCalculator();

        var candles = MarketCandleFactory.CreateCandles(10).ToList();

        candles[5] = candles[5] with
        {
            High = 1m
        };

        Assert.Throws<ArgumentException>(() => calculator.Calculate(candles));
    }

    [Fact]
    public void Calculate_WithSufficientCandles_ReturnsVolumeReading()
    {
        var calculator = CreateCalculator();
        var candles = MarketCandleFactory.CreateCandles(10);

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);
        Assert.Equal(3, result.Period);
    }

    [Fact]
    public void Calculate_ExcludesCurrentCandleFromAverageVolume()
    {
        var calculator = CreateCalculator();

        var candles = MarketCandleFactory.CreateCandles(4, _ => 100m)
            .Select((candle, index) => candle with
            {
                Volume = index switch
                {
                    0 => 100m,
                    1 => 200m,
                    2 => 300m,
                    3 => 1000m,
                    _ => 0m
                }
            })
            .ToList();

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);
        Assert.Equal(1000m, result.CurrentVolume);

        // Average of the previous three candles:
        // (100 + 200 + 300) / 3 = 200.
        Assert.Equal(200m, result.AverageVolume);
    }

    [Fact]
    public void Calculate_WithIdenticalVolumes_ReturnsSameAverageVolume()
    {
        var calculator = CreateCalculator();

        var candles = MarketCandleFactory.CreateCandles(10, _ => 100m)
            .Select(candle => candle with
            {
                Volume = 500m
            })
            .ToList();

        var result = calculator.Calculate(candles);

        Assert.NotNull(result);
        Assert.Equal(500m, result.CurrentVolume);
        Assert.Equal(500m, result.AverageVolume);
    }
}
