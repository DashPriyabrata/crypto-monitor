using CryptoMonitor.Analysis.Signals.Services;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Tests.Signals;

public sealed class SignalGeneratorTests
{
    private readonly SignalGenerator _generator = new();

    [Fact]
    public void Generate_BullishConditions_ReturnsBuySignal()
    {
        var snapshot = CreateSnapshot();

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Buy, result.Direction);
        Assert.Equal(SignalStrength.Strong, result.Strength);
        Assert.Equal(snapshot.ClosePrice, result.TriggerPrice);
        Assert.Equal(snapshot.Pair, result.Pair);
        Assert.Equal(snapshot.Interval, result.Interval);
        Assert.Equal(snapshot.CandleCloseTimeUtc, result.GeneratedAtUtc);
    }

    [Fact]
    public void Generate_BearishConditions_ReturnsSellSignal()
    {
        var snapshot = CreateSnapshot(isBullish: false);

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Sell, result.Direction);
        Assert.Equal(SignalStrength.Strong, result.Strength);
    }

    [Fact]
    public void Generate_AdxBelow20_ReturnsWeakSignal()
    {
        var snapshot = CreateSnapshot() with
        {
            Adx = CreateAdx(19.99m)
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Buy, result.Direction);
        Assert.Equal(SignalStrength.Weak, result.Strength);
    }

    [Fact]
    public void Generate_AdxBetween20And25_ReturnsModerateSignal()
    {
        var snapshot = CreateSnapshot() with
        {
            Adx = CreateAdx(22m)
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalStrength.Moderate, result.Strength);
    }

    [Fact]
    public void Generate_AdxAt25_ReturnsStrongSignal()
    {
        var snapshot = CreateSnapshot() with
        {
            Adx = CreateAdx(25m)
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalStrength.Strong, result.Strength);
    }

    [Fact]
    public void Generate_SidewaysMarket_ReturnsWeakSignal()
    {
        var snapshot = CreateSnapshot() with
        {
            MarketTrend = CreateTrend(TrendDirection.Sideways)
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Buy, result.Direction);
        Assert.Equal(SignalStrength.Weak, result.Strength);
    }

    [Fact]
    public void Generate_UnknownMarket_ReturnsWeakSignal()
    {
        var snapshot = CreateSnapshot() with
        {
            MarketTrend = CreateTrend(TrendDirection.Unknown)
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Buy, result.Direction);
        Assert.Equal(SignalStrength.Weak, result.Strength);
    }

    [Fact]
    public void Generate_MissingRsi_ReturnsNull()
    {
        var snapshot = CreateSnapshot() with
        {
            Rsi = null
        };

        var result = _generator.Generate(snapshot);

        Assert.Null(result);
    }

    [Fact]
    public void Generate_MissingMacd_ReturnsNull()
    {
        var snapshot = CreateSnapshot() with
        {
            Macd = null
        };

        var result = _generator.Generate(snapshot);

        Assert.Null(result);
    }

    [Fact]
    public void Generate_MissingAdx_ReturnsWeakSignal()
    {
        var snapshot = CreateSnapshot() with
        {
            Adx = null
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Buy, result.Direction);
        Assert.Equal(SignalStrength.Weak, result.Strength);
    }

    [Fact]
    public void Generate_MissingEma200_ReturnsWeakSignal()
    {
        var snapshot = CreateSnapshot() with
        {
            Emas = CreateSnapshot().Emas
                .Where(x => x.Period != 200)
                .ToList()
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Buy, result.Direction);
        Assert.Equal(SignalStrength.Weak, result.Strength);
    }

    [Fact]
    public void Generate_ConflictingEmaAlignment_ReturnsWeakSignal()
    {
        var snapshot = CreateSnapshot() with
        {
            Emas =
            [
                new EmaReading { Period = 20, Value = 90m },
                new EmaReading { Period = 50, Value = 100m },
                new EmaReading { Period = 200, Value = 80m }
            ]
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Buy, result.Direction);
        Assert.Equal(SignalStrength.Weak, result.Strength);
    }

    [Fact]
    public void Generate_BullishTrendWithBearishMacd_ReturnsWeakBuySignal()
    {
        var snapshot = CreateSnapshot() with
        {
            Macd = new MacdReading
            {
                FastPeriod = 12,
                SlowPeriod = 26,
                SignalPeriod = 9,
                MacdLine = 1m,
                SignalLine = 2m,
                Histogram = -1m
            }
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Buy, result.Direction);
        Assert.Equal(SignalStrength.Weak, result.Strength);
    }

    [Fact]
    public void Generate_OverboughtRsi_ReturnsWeakBuySignal()
    {
        var snapshot = CreateSnapshot() with
        {
            Rsi = new RsiReading
            {
                Period = 14,
                Value = 70m
            }
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Buy, result.Direction);
        Assert.Equal(SignalStrength.Weak, result.Strength);
    }

    [Fact]
    public void Generate_OversoldRsi_ReturnsWeakSellSignal()
    {
        var snapshot = CreateSnapshot(isBullish: false) with
        {
            Rsi = new RsiReading
            {
                Period = 14,
                Value = 30m
            }
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Sell, result.Direction);
        Assert.Equal(SignalStrength.Weak, result.Strength);
    }

    [Fact]
    public void Generate_ValidSignal_IncludesCoreEvidence()
    {
        var snapshot = CreateSnapshot();

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);

        Assert.Contains(result.Evidence, x => x.Type == EvidenceType.MovingAverage);
        Assert.Contains(result.Evidence, x => x.Type == EvidenceType.MarketTrend);
        Assert.Contains(result.Evidence, x => x.Type == EvidenceType.Macd);
        Assert.Contains(result.Evidence, x => x.Type == EvidenceType.Rsi);
    }

    [Fact]
    public void Generate_VolumeAboveAverage_AddsSupportingEvidence()
    {
        var snapshot = CreateSnapshot() with
        {
            Volume = new VolumeReading
            {
                Period = 20,
                CurrentVolume = 1500m,
                AverageVolume = 1000m
            }
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);

        var volumeEvidence = Assert.Single(result.Evidence, x => x.Type == EvidenceType.Volume);

        Assert.Equal(EvidenceAssessment.Neutral, volumeEvidence.Assessment);
    }

    [Fact]
    public void Generate_VolumeBelowAverage_AddsNeutralEvidence()
    {
        var snapshot = CreateSnapshot() with
        {
            Volume = new VolumeReading
            {
                Period = 20,
                CurrentVolume = 800m,
                AverageVolume = 1000m
            }
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);

        var volumeEvidence = Assert.Single(result.Evidence, x => x.Type == EvidenceType.Volume);

        Assert.Equal(EvidenceAssessment.Neutral, volumeEvidence.Assessment);
    }

    [Fact]
    public void Generate_OpposingPriceAction_AddsOpposingEvidence()
    {
        var snapshot = CreateSnapshot() with
        {
            PriceActions =
            [
                new PriceActionReading
                {
                    Pattern = PriceActionPattern.BearishEngulfing,
                    Interval = CandleInterval.FourHours,
                    DetectedAtUtc = DateTimeOffset.UtcNow,
                    PatternStartTimeUtc = DateTimeOffset.UtcNow.AddHours(-8),
                    PatternEndTimeUtc = DateTimeOffset.UtcNow.AddHours(-4)
                }
            ]
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);

        var priceActionEvidence = Assert.Single(result.Evidence, x => x.Type == EvidenceType.PriceAction);

        Assert.Equal(EvidenceAssessment.Opposes, priceActionEvidence.Assessment);
    }

    [Fact]
    public void Generate_UnknownMarketTrend_AddsNeutralEvidence()
    {
        var snapshot = CreateSnapshot() with
        {
            MarketTrend = CreateTrend(TrendDirection.Unknown)
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);

        var trendEvidence = Assert.Single(result.Evidence, x => x.Type == EvidenceType.MarketTrend);

        Assert.Equal(EvidenceAssessment.Neutral, trendEvidence.Assessment);
    }

    [Fact]
    public void Generate_NullSnapshot_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _generator.Generate(null!));
    }

    [Fact]
    public void Generate_ValidSignal_IncludesAdxEvidence()
    {
        var snapshot = CreateSnapshot();

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);

        var adxEvidence = Assert.Single(result.Evidence, x => x.Type == EvidenceType.Adx);

        Assert.Equal(EvidenceAssessment.Neutral, adxEvidence.Assessment);
        Assert.Equal(snapshot.Adx!.Adx, adxEvidence.ObservedValue);
    }

    [Fact]
    public void Generate_SupportResistanceAvailable_IncludesNearestLevels()
    {
        var snapshot = CreateSnapshot() with
        {
            SupportResistance = new SupportResistanceReading
            {
                SupportLevels =
                [
                    new PriceLevel { Price = 95m, TouchCount = 3 },
                    new PriceLevel { Price = 98m, TouchCount = 2 },
                    new PriceLevel { Price = 90m, TouchCount = 4 }
                ],
                ResistanceLevels =
                [
                    new PriceLevel { Price = 105m, TouchCount = 3 },
                    new PriceLevel { Price = 102m, TouchCount = 2 },
                    new PriceLevel { Price = 110m, TouchCount = 4 }
                ]
            }
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);

        var supportEvidence = Assert.Single(
            result.Evidence,
            x => x.Type == EvidenceType.SupportResistance &&
                 x.ObservedValue == 98m);

        var resistanceEvidence = Assert.Single(
            result.Evidence,
            x => x.Type == EvidenceType.SupportResistance &&
                 x.ObservedValue == 102m);

        Assert.Equal(EvidenceAssessment.Neutral, supportEvidence.Assessment);
        Assert.Equal(EvidenceAssessment.Neutral, resistanceEvidence.Assessment);
    }

    [Fact]
    public void Generate_BearishTrendWithTwoBullishVotes_ReturnsWeakBuy()
    {
        var snapshot = CreateSnapshot(isBullish: false) with
        {
            Emas =
            [
                new EmaReading { Period = 20, Value = 110m },
                new EmaReading { Period = 50, Value = 105m },
                new EmaReading { Period = 200, Value = 95m }
            ],
            Rsi = new RsiReading
            {
                Period = 14,
                Value = 60m
            }
            // MACD remains bearish: two bullish votes, one bearish vote.
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Buy, result.Direction);
        Assert.Equal(SignalStrength.Weak, result.Strength);

        var trendEvidence = Assert.Single(result.Evidence, x => x.Type == EvidenceType.MarketTrend);
        Assert.Equal(EvidenceAssessment.Opposes, trendEvidence.Assessment);
    }

    [Fact]
    public void Generate_BearishTrendWithThreeBullishVotes_ReturnsWeakBuySignal()
    {
        var snapshot = CreateSnapshot() with
        {
            MarketTrend = CreateTrend(TrendDirection.Bearish)
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Buy, result.Direction);
        Assert.Equal(SignalStrength.Weak, result.Strength);
    }

    [Fact]
    public void Generate_BullishTrendWithTwoBearishVotes_ReturnsWeakSell()
    {
        var snapshot = CreateSnapshot(isBullish: true) with
        {
            Emas =
            [
                new EmaReading { Period = 20, Value = 90m },
                new EmaReading { Period = 50, Value = 95m },
                new EmaReading { Period = 200, Value = 105m }
            ],
            Rsi = new RsiReading
            {
                Period = 14,
                Value = 40m
            }
            // MACD remains bullish: two bearish votes, one bullish vote.
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Sell, result.Direction);
        Assert.Equal(SignalStrength.Weak, result.Strength);

        var trendEvidence = Assert.Single(result.Evidence, x => x.Type == EvidenceType.MarketTrend);
        Assert.Equal(EvidenceAssessment.Opposes, trendEvidence.Assessment);
    }

    [Fact]
    public void Generate_BullishTrendWithThreeBearishVotes_ReturnsWeakSellSignal()
    {
        var snapshot = CreateSnapshot(isBullish: false) with
        {
            MarketTrend = CreateTrend(TrendDirection.Bullish)
        };

        var result = _generator.Generate(snapshot);

        Assert.NotNull(result);
        Assert.Equal(SignalDirection.Sell, result.Direction);
        Assert.Equal(SignalStrength.Weak, result.Strength);
    }

    private static MarketIndicatorSnapshot CreateSnapshot(bool isBullish = true)
    {
        return new MarketIndicatorSnapshot
        {
            Pair = new TradingPair
            {
                BaseAsset = "DASH",
                QuoteAsset = "USDT"
            },
            Interval = CandleInterval.FourHours,
            CandleCloseTimeUtc = DateTimeOffset.UtcNow,
            ClosePrice = 100m,

            Emas = isBullish
                ?
                [
                    new EmaReading { Period = 20, Value = 110m },
                    new EmaReading { Period = 50, Value = 105m },
                    new EmaReading { Period = 200, Value = 95m }
                ]
                :
                [
                    new EmaReading { Period = 20, Value = 90m },
                    new EmaReading { Period = 50, Value = 95m },
                    new EmaReading { Period = 200, Value = 105m }
                ],

            Rsi = new RsiReading
            {
                Period = 14,
                Value = isBullish ? 60m : 40m
            },

            Macd = new MacdReading
            {
                FastPeriod = 12,
                SlowPeriod = 26,
                SignalPeriod = 9,
                MacdLine = isBullish ? 2m : -2m,
                SignalLine = isBullish ? 1m : -1m,
                Histogram = isBullish ? 1m : -1m
            },

            Adx = CreateAdx(30m),

            MarketTrend = CreateTrend(isBullish ? TrendDirection.Bullish : TrendDirection.Bearish)
        };
    }

    private static AdxReading CreateAdx(decimal value)
    {
        return new AdxReading
        {
            Period = 14,
            Adx = value,
            PositiveDi = 30m,
            NegativeDi = 10m,
            Adxr = value
        };
    }

    private static MarketTrendReading CreateTrend(TrendDirection direction)
    {
        return new MarketTrendReading
        {
            Interval = CandleInterval.FourHours,
            Direction = direction,
            Strength = SignalStrength.Strong,
            EvaluatedAtUtc = DateTimeOffset.UtcNow
        };
    }
}
