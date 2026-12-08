using CryptoMonitor.Analysis.Notifications;
using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Evidence;
using CryptoMonitor.Domain.Trading;
using CryptoMonitor.Infrastructure.Notifications.Services;
using Microsoft.Extensions.Options;

namespace CryptoMonitor.Tests.Notifications;

public sealed class TelegramNotificationMessageFormatterTests
{
    private readonly TelegramNotificationMessageFormatter _formatter = new(Options.Create(new NotificationMessageOptions
        {
            TimeZoneId = "Asia/Singapore"
        }));

    [Fact]
    public void Format_AlertWithoutSetup_ReturnsFormattedMessage()
    {
        var alert = new MarketAlert
        {
            Id = Guid.NewGuid(),
            Pair = new TradingPair
            {
                BaseAsset = "ZEC",
                QuoteAsset = "USDT"
            },
            Interval = CandleInterval.FourHours,
            Type = AlertType.BuyConfirmed,
            Strength = SignalStrength.Strong,
            Status = AlertStatus.Confirmed,
            GeneratedAtUtc = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
            TriggerPrice = 250.50m
        };

        var message = _formatter.Format(alert);

        Assert.Contains("<b>🟢 BUY CONFIRMED</b>", message);
        Assert.Contains("<b>ZEC / USDT</b>", message);
        Assert.Contains("<b>Timeframe:</b> 4H", message);
        Assert.Contains("<b>Strength:</b> Strong", message);
        Assert.Contains("<b>Trigger Price:</b> 250.5 USDT", message);
        Assert.Contains("<b>Generated:</b>", message);
        Assert.Contains("18:00:00 (UTC+08:00)", message);
        Assert.Contains("01 Dec 2026", message);

        Assert.DoesNotContain("Trade Setup", message);
        Assert.DoesNotContain("Evidence", message);
    }

    [Fact]
    public void Format_AlertWithTradeSetup_IncludesSetupDetails()
    {
        var alert = new MarketAlert
        {
            Id = Guid.NewGuid(),
            Pair = new TradingPair
            {
                BaseAsset = "ZEC",
                QuoteAsset = "USDT"
            },
            Interval = CandleInterval.FourHours,
            Type = AlertType.BuyConfirmed,
            Strength = SignalStrength.Strong,
            Status = AlertStatus.Confirmed,
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TriggerPrice = 250.50m,
            Setup = new TradeSetup
            {
                EntryPriceLow = 248m,
                EntryPriceHigh = 250m,
                StopLossPrice = 240m,
                TargetPrices = [260m, 275.50m],
                RiskRewardRatio = 2.5m
            }
        };

        var message = _formatter.Format(alert);

        Assert.Contains("<b>Trade Setup</b>", message);
        Assert.Contains("<b>Entry:</b> 248 USDT - 250 USDT", message);
        Assert.Contains("<b>Stop Loss:</b> 240 USDT", message);
        Assert.Contains("<b>Target 1:</b> 260 USDT", message);
        Assert.Contains("<b>Target 2:</b> 275.5 USDT", message);
        Assert.Contains("<b>R:R:</b> 2.5", message);
    }

    [Fact]
    public void Format_DynamicValues_EncodesHtmlCharacters()
    {
        var alert = new MarketAlert
        {
            Id = Guid.NewGuid(),
            Pair = new TradingPair
            {
                BaseAsset = "<ZEC>",
                QuoteAsset = "USDT&"
            },
            Interval = CandleInterval.FourHours,
            Type = AlertType.BuyConfirmed,
            Strength = SignalStrength.Strong,
            Status = AlertStatus.Confirmed,
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TriggerPrice = 250m
        };

        var message = _formatter.Format(alert);

        Assert.Contains("&lt;ZEC&gt; / USDT&amp;", message);
        Assert.Contains("250 USDT&amp;", message);
        Assert.DoesNotContain("<ZEC>", message);
    }

    [Fact]
    public void Format_AlertWithEvidence_UsesCompactEvidenceLayout()
    {
        var alert = new MarketAlert
        {
            Id = Guid.NewGuid(),
            Pair = new TradingPair
            {
                BaseAsset = "BTC",
                QuoteAsset = "USDT"
            },
            Interval = CandleInterval.FourHours,
            Type = AlertType.SellWarning,
            Strength = SignalStrength.Moderate,
            Status = AlertStatus.Confirmed,
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TriggerPrice = 775m,
            Evidence =
            [
                new SignalEvidence
                {
                    Type = EvidenceType.MovingAverage,
                    Assessment = EvidenceAssessment.Opposes,
                    Description = "EMA 20 and EMA 50 do not confirm bearish alignment."
                },
                new SignalEvidence
                {
                    Type = EvidenceType.MarketTrend,
                    Assessment = EvidenceAssessment.Opposes,
                    Description = "Current market trend: Sideways."
                },
                new SignalEvidence
                {
                    Type = EvidenceType.Macd,
                    Assessment = EvidenceAssessment.Supports,
                    Description = "MACD confirms bearish momentum."
                },
                new SignalEvidence
                {
                    Type = EvidenceType.Rsi,
                    Assessment = EvidenceAssessment.Supports,
                    Description = "RSI supports bearish momentum."
                },
                new SignalEvidence
                {
                    Type = EvidenceType.Adx,
                    Assessment = EvidenceAssessment.Neutral,
                    Description = "ADX indicates a weak trend."
                },
                new SignalEvidence
                {
                    Type = EvidenceType.Volume,
                    Assessment = EvidenceAssessment.Neutral,
                    Description = "Current volume is not above its average."
                },
                new SignalEvidence
                {
                    Type = EvidenceType.SupportResistance,
                    Assessment = EvidenceAssessment.Neutral,
                    Description = "Nearest support level: 742.02.",
                    ObservedValue = 742.02m
                },
                new SignalEvidence
                {
                    Type = EvidenceType.SupportResistance,
                    Assessment = EvidenceAssessment.Neutral,
                    Description = "Nearest resistance level: 808.78.",
                    ObservedValue = 808.78m
                },
                new SignalEvidence
                {
                    Type = EvidenceType.PriceAction,
                    Assessment = EvidenceAssessment.Opposes,
                    Description = "Latest detected price action: Bullish Engulfing."
                }
            ]
        };

        var message = _formatter.Format(alert);

        Assert.Contains("• <b>Moving Average:</b> EMA 20 and EMA 50 do not confirm bearish alignment. [Opposes]", message);
        Assert.Contains("• <b>Market Trend:</b> Sideways. [Opposes]", message);
        Assert.Contains("• <b>MACD:</b> MACD confirms bearish momentum. [Supports]", message);
        Assert.Contains("• <b>RSI:</b> RSI supports bearish momentum. [Supports]", message);
        Assert.Contains("• <b>ADX:</b> Trend strength is weak. [Neutral]", message);
        Assert.Contains("• <b>Volume:</b> Below average volume. [Neutral]", message);
        Assert.Contains("• Support ($742.02) / Resistance ($808.78). [Neutral]", message);
        Assert.Contains("• <b>Price Action:</b> Bullish Engulfing. [Opposes]", message);
        Assert.Equal(1, message.Split("Support ($742.02)").Length - 1);
    }

    [Fact]
    public void Constructor_InvalidTimeZone_ThrowsTimeZoneNotFoundException()
    {
        var options = Options.Create(new NotificationMessageOptions
        {
            TimeZoneId = "Invalid/TimeZone"
        });

        Assert.Throws<TimeZoneNotFoundException>(() => new TelegramNotificationMessageFormatter(options));
    }

    [Fact]
    public void Format_NullAlert_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _formatter.Format(null!));
    }
}
