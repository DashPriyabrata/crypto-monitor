using CryptoMonitor.Analysis.MarketTrend.Services;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Tests.MarketTrend;

public class MarketTrendCalculatorTests
{
    private readonly MarketTrendCalculator _calculator = new();

    [Fact]
    public void Calculate_WithNullSnapshot_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _calculator.Calculate(null!));
    }

    [Fact]
    public void Calculate_WithBullishEmaAlignment_ReturnsBullishTrend()
    {
        var snapshot = CreateSnapshot(fastEma: 110m, mediumEma: 105m, slowEma: 100m);

        var result = _calculator.Calculate(snapshot);

        Assert.Equal(TrendDirection.Bullish, result.Direction);
    }

    [Fact]
    public void Calculate_WithBearishEmaAlignment_ReturnsBearishTrend()
    {
        var snapshot = CreateSnapshot(fastEma: 90m, mediumEma: 95m, slowEma: 100m);

        var result = _calculator.Calculate(snapshot);

        Assert.Equal(TrendDirection.Bearish, result.Direction);
    }

    [Fact]
    public void Calculate_WithMixedEmaAlignment_ReturnsSidewaysTrend()
    {
        var snapshot = CreateSnapshot(fastEma: 110m, mediumEma: 95m, slowEma: 100m);

        var result = _calculator.Calculate(snapshot);

        Assert.Equal(TrendDirection.Sideways, result.Direction);
    }

    [Fact]
    public void Calculate_WithMissingEma_ReturnsSidewaysTrend()
    {
        var snapshot = CreateSnapshot(fastEma: 110m, mediumEma: 105m, slowEma: null);

        var result = _calculator.Calculate(snapshot);

        Assert.Equal(TrendDirection.Unknown, result.Direction);
    }

    [Theory]
    [InlineData(15, SignalStrength.Weak)]
    [InlineData(19.99, SignalStrength.Weak)]
    [InlineData(20, SignalStrength.Moderate)]
    [InlineData(24.99, SignalStrength.Moderate)]
    [InlineData(25, SignalStrength.Strong)]
    [InlineData(40, SignalStrength.Strong)]
    public void Calculate_WithAdxValue_ReturnsExpectedStrength(double adxValue, SignalStrength expectedStrength)
    {
        var snapshot = CreateSnapshot(adx: (decimal)adxValue);

        var result = _calculator.Calculate(snapshot);

        Assert.Equal(expectedStrength, result.Strength);
    }

    [Fact]
    public void Calculate_WithMissingAdx_ReturnsWeakStrength()
    {
        var snapshot = CreateSnapshot(adx: null);

        var result = _calculator.Calculate(snapshot);

        Assert.Equal(SignalStrength.Weak, result.Strength);
    }

    [Fact]
    public void Calculate_CopiesIntervalAndEvaluationTimeFromSnapshot()
    {
        var snapshot = CreateSnapshot();

        var result = _calculator.Calculate(snapshot);

        Assert.Equal(snapshot.Interval, result.Interval);
        Assert.Equal(snapshot.CandleCloseTimeUtc, result.EvaluatedAtUtc);
    }

    private static MarketIndicatorSnapshot CreateSnapshot(decimal? fastEma = 110m, decimal? mediumEma = 105m, decimal? slowEma = 100m, decimal? adx = 30m)
    {
        var emas = new List<EmaReading>();

        if (fastEma.HasValue)
        {
            emas.Add(new EmaReading
            {
                Period = 20,
                Value = fastEma.Value
            });
        }

        if (mediumEma.HasValue)
        {
            emas.Add(new EmaReading
            {
                Period = 50,
                Value = mediumEma.Value
            });
        }

        if (slowEma.HasValue)
        {
            emas.Add(new EmaReading
            {
                Period = 200,
                Value = slowEma.Value
            });
        }

        return new MarketIndicatorSnapshot
        {
            Pair = new TradingPair
            {
                BaseAsset = "DASH",
                QuoteAsset = "USDT"
            },
            Interval = CandleInterval.FourHours,
            CandleCloseTimeUtc = DateTimeOffset.UnixEpoch,
            ClosePrice = 100m,
            Emas = emas,
            Adx = adx.HasValue
                ? new AdxReading
                {
                    Period = 14,
                    Adx = adx
                }
                : null
        };
    }
}
