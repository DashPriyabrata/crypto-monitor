using CryptoMonitor.Analysis.Notifications;
using CryptoMonitor.Analysis.Notifications.Services;
using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Notifications;
using CryptoMonitor.Domain.Trading;
using Microsoft.Extensions.Options;

namespace CryptoMonitor.Tests.Notifications;

public sealed class NotificationPolicyTests
{
    private static readonly DateTimeOffset EvaluatedAtUtc = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);
    private readonly NotificationPolicy _policy = new(Options.Create(new NotificationOptions
    {
        DailyOrdinaryLimit = 12,
        OrdinaryCooldownMinutes = 30,
        DeliveryClaimLeaseMinutes = 2
    }));

    [Theory]
    [InlineData(AlertType.BuyConfirmed)]
    [InlineData(AlertType.SellConfirmed)]
    [InlineData(AlertType.BuyReversal)]
    [InlineData(AlertType.SellReversal)]
    public void Evaluate_PriorityAlert_AllowsNotificationRegardlessOfLimits(
        AlertType alertType)
    {
        var alert = CreateAlert(alertType);

        var pairState = CreatePairState(cooldownUntilUtc: EvaluatedAtUtc.AddHours(1));

        var dailyState = CreateDailyBudgetState(
            dateUtc: DateOnly.FromDateTime(EvaluatedAtUtc.UtcDateTime),
            notificationsSent: 12);

        var result = _policy.Evaluate(
            alert,
            pairState,
            dailyState,
            EvaluatedAtUtc);

        Assert.True(result.IsAllowed);
        Assert.True(result.IsPriority);
    }

    [Theory]
    [InlineData(AlertType.BuyWarning)]
    [InlineData(AlertType.SellWarning)]
    public void Evaluate_OrdinaryAlertWithoutLimits_AllowsNotification(AlertType alertType)
    {
        var result = _policy.Evaluate(
            CreateAlert(alertType),
            pairState: null,
            dailyBudgetState: null,
            EvaluatedAtUtc);

        Assert.True(result.IsAllowed);
        Assert.False(result.IsPriority);
    }

    [Fact]
    public void Evaluate_OrdinaryAlertDuringCooldown_BlocksNotification()
    {
        var pairState = CreatePairState(cooldownUntilUtc: EvaluatedAtUtc.AddMinutes(10));

        var result = _policy.Evaluate(
            CreateAlert(AlertType.BuyWarning),
            pairState,
            dailyBudgetState: null,
            EvaluatedAtUtc);

        Assert.False(result.IsAllowed);
        Assert.False(result.IsPriority);
    }

    [Fact]
    public void Evaluate_OrdinaryAlertAtCooldownExpiry_AllowsNotification()
    {
        var pairState = CreatePairState(
            cooldownUntilUtc: EvaluatedAtUtc);

        var result = _policy.Evaluate(
            CreateAlert(AlertType.BuyWarning),
            pairState,
            dailyBudgetState: null,
            EvaluatedAtUtc);

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public void Evaluate_UsesLastNotificationTimestampWhenCooldownExpiryIsMissing()
    {
        var pairState = new PairNotificationState
        {
            Pair = CreatePair(),
            LastOrdinaryNotificationAtUtc = EvaluatedAtUtc.AddMinutes(-20),
            OrdinaryCooldownUntilUtc = null
        };

        var result = _policy.Evaluate(
            CreateAlert(AlertType.BuyWarning),
            pairState,
            dailyBudgetState: null,
            EvaluatedAtUtc);

        Assert.False(result.IsAllowed);
    }

    [Fact]
    public void Evaluate_OrdinaryAlertAfterFallbackCooldownExpiry_AllowsNotification()
    {
        var pairState = new PairNotificationState
        {
            Pair = CreatePair(),
            LastOrdinaryNotificationAtUtc = EvaluatedAtUtc.AddMinutes(-30),
            OrdinaryCooldownUntilUtc = null
        };

        var result = _policy.Evaluate(
            CreateAlert(AlertType.BuyWarning),
            pairState,
            dailyBudgetState: null,
            EvaluatedAtUtc);

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public void Evaluate_OrdinaryAlertWhenDailyBudgetIsExhausted_BlocksNotification()
    {
        var dailyState = CreateDailyBudgetState(dateUtc: DateOnly.FromDateTime(EvaluatedAtUtc.UtcDateTime), notificationsSent: 12);

        var result = _policy.Evaluate(
            CreateAlert(AlertType.BuyWarning),
            pairState: null,
            dailyState,
            EvaluatedAtUtc);

        Assert.False(result.IsAllowed);
        Assert.False(result.IsPriority);
    }

    [Fact]
    public void Evaluate_OrdinaryAlertWhenDailyBudgetIsNotExhausted_AllowsNotification()
    {
        var dailyState = CreateDailyBudgetState(dateUtc: DateOnly.FromDateTime(EvaluatedAtUtc.UtcDateTime), notificationsSent: 11);

        var result = _policy.Evaluate(
            CreateAlert(AlertType.SellWarning),
            pairState: null,
            dailyState,
            EvaluatedAtUtc);

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public void Evaluate_OrdinaryAlertWithPreviousDaysBudget_UsesFreshDailyCount()
    {
        var dailyState = CreateDailyBudgetState(dateUtc: DateOnly.FromDateTime(EvaluatedAtUtc.AddDays(-1).UtcDateTime), notificationsSent: 12);

        var result = _policy.Evaluate(
            CreateAlert(AlertType.BuyWarning),
            pairState: null,
            dailyState,
            EvaluatedAtUtc);

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public void Evaluate_PairStateForDifferentPair_ThrowsArgumentException()
    {
        var pairState = new PairNotificationState
        {
            Pair = new TradingPair
            {
                BaseAsset = "ZEC",
                QuoteAsset = "USDT"
            },
            OrdinaryCooldownUntilUtc = EvaluatedAtUtc.AddMinutes(10)
        };

        var alert = CreateAlert(AlertType.BuyWarning);

        Assert.Throws<ArgumentException>(() =>
            _policy.Evaluate(
                alert,
                pairState,
                dailyBudgetState: null,
                EvaluatedAtUtc));
    }

    [Fact]
    public void Evaluate_NullAlert_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            _policy.Evaluate(
                null!,
                pairState: null,
                dailyBudgetState: null,
                EvaluatedAtUtc));
    }

    [Fact]
    public void Evaluate_UnsupportedAlertType_ThrowsArgumentOutOfRangeException()
    {
        var alert = CreateAlert((AlertType)999);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _policy.Evaluate(
                alert,
                pairState: null,
                dailyBudgetState: null,
                EvaluatedAtUtc));
    }

    [Fact]
    public void Evaluate_CustomDailyLimitIsReached_BlocksNotification()
    {
        var policy = new NotificationPolicy(Options.Create(new NotificationOptions
            {
                DailyOrdinaryLimit = 5,
                OrdinaryCooldownMinutes = 30,
                DeliveryClaimLeaseMinutes = 2
            }));

        var dailyState = new DailyNotificationBudgetState
        {
            DateUtc = DateOnly.FromDateTime(EvaluatedAtUtc.UtcDateTime),
            OrdinaryNotificationsSent = 5,
            DailyLimit = 5,
            LastUpdatedAtUtc = EvaluatedAtUtc
        };

        var result = policy.Evaluate(
            CreateAlert(AlertType.BuyWarning),
            pairState: null,
            dailyState,
            EvaluatedAtUtc);

        Assert.False(result.IsAllowed);
        Assert.False(result.IsPriority);
    }

    private static MarketAlert CreateAlert(AlertType alertType)
    {
        return new MarketAlert
        {
            Id = Guid.NewGuid(),
            Pair = CreatePair(),
            Interval = CandleInterval.FourHours,
            Type = alertType,
            Strength = SignalStrength.Moderate,
            Status = AlertStatus.Active,
            GeneratedAtUtc = EvaluatedAtUtc,
            TriggerPrice = 100m
        };
    }

    private static TradingPair CreatePair()
    {
        return new TradingPair
        {
            BaseAsset = "DASH",
            QuoteAsset = "USDT"
        };
    }

    private static PairNotificationState CreatePairState(DateTimeOffset? cooldownUntilUtc)
    {
        return new PairNotificationState
        {
            Pair = CreatePair(),
            OrdinaryCooldownUntilUtc = cooldownUntilUtc
        };
    }

    private static DailyNotificationBudgetState CreateDailyBudgetState(DateOnly dateUtc, int notificationsSent)
    {
        return new DailyNotificationBudgetState
        {
            DateUtc = dateUtc,
            OrdinaryNotificationsSent = notificationsSent,
            DailyLimit = 12,
            LastUpdatedAtUtc = EvaluatedAtUtc
        };
    }
}
