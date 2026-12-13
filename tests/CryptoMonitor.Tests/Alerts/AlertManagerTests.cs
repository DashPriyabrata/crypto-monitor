using CryptoMonitor.Analysis.Alerts.Services;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Tests.Alerts;

public sealed class AlertManagerTests
{
    private readonly AlertManager _manager = new();

    [Fact]
    public void Process_FirstWeakBuySignal_CreatesBuyWarning()
    {
        var signal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak);

        var result = _manager.Process(signal, null, signal.GeneratedAtUtc);

        Assert.NotNull(result.Alert);
        Assert.Equal(AlertType.BuyWarning, result.Alert.Type);
        Assert.Equal(AlertStatus.Active, result.Alert.Status);
        Assert.Equal(SignalStrength.Weak, result.Alert.Strength);

        Assert.NotNull(result.TrackingState);
        Assert.NotNull(result.TrackingState.CurrentEpisodeId);
        Assert.Equal(result.Alert.Id, result.TrackingState.CurrentAlertId);
        Assert.False(result.TrackingState.HasNotifiedCurrentEpisode);
    }

    [Fact]
    public void Process_FirstModerateBuySignal_CreatesBuyConfirmed()
    {
        var signal = CreateSignal(SignalDirection.Buy, SignalStrength.Moderate);

        var result = _manager.Process(signal, null, signal.GeneratedAtUtc);

        Assert.NotNull(result.Alert);
        Assert.Equal(AlertType.BuyConfirmed, result.Alert.Type);
        Assert.Equal(AlertStatus.Confirmed, result.Alert.Status);
    }

    [Fact]
    public void Process_RepeatedWeakBuySignal_DoesNotCreateDuplicateAlert()
    {
        var signal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak);
        var firstResult = _manager.Process(signal, null, signal.GeneratedAtUtc);

        var repeatedResult = _manager.Process(signal, firstResult.TrackingState, signal.GeneratedAtUtc.AddMinutes(5));

        Assert.Null(repeatedResult.Alert);
        Assert.Equal(firstResult.TrackingState!.CurrentEpisodeId, repeatedResult.TrackingState!.CurrentEpisodeId);
        Assert.Equal(firstResult.TrackingState.CurrentAlertId, repeatedResult.TrackingState.CurrentAlertId);
        Assert.Equal(signal.GeneratedAtUtc.AddMinutes(5), repeatedResult.TrackingState.LastEvaluatedAtUtc);
    }

    [Fact]
    public void Process_WeakBuyUpgradesToStrongBuy_CreatesConfirmationInSameEpisode()
    {
        var warningSignal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak);

        var warningResult = _manager.Process(warningSignal, null, warningSignal.GeneratedAtUtc);

        var confirmedSignal = CreateSignal(SignalDirection.Buy, SignalStrength.Strong);

        var confirmedResult = _manager.Process(confirmedSignal,
            warningResult.TrackingState,
            warningSignal.GeneratedAtUtc.AddMinutes(5));

        Assert.NotNull(confirmedResult.Alert);
        Assert.Equal(AlertType.BuyConfirmed, confirmedResult.Alert.Type);
        Assert.Equal(AlertStatus.Confirmed, confirmedResult.Alert.Status);

        Assert.Equal(warningResult.TrackingState!.CurrentEpisodeId, confirmedResult.TrackingState!.CurrentEpisodeId);

        Assert.NotEqual(warningResult.TrackingState.CurrentAlertId, confirmedResult.TrackingState.CurrentAlertId);

        Assert.False(confirmedResult.TrackingState.HasNotifiedCurrentEpisode);
    }

    [Fact]
    public void Process_RepeatedConfirmedBuySignal_DoesNotCreateDuplicateAlert()
    {
        var signal = CreateSignal(SignalDirection.Buy, SignalStrength.Strong);

        var firstResult = _manager.Process(signal, null, signal.GeneratedAtUtc);

        var repeatedResult = _manager.Process(
            signal,
            firstResult.TrackingState,
            signal.GeneratedAtUtc.AddMinutes(5));

        Assert.Null(repeatedResult.Alert);
        Assert.Equal(firstResult.TrackingState!.CurrentAlertId, repeatedResult.TrackingState!.CurrentAlertId);
    }

    [Fact]
    public void Process_ConfirmedBuyDowngradesToWeak_DoesNotCreateWarning()
    {
        var confirmedSignal = CreateSignal(SignalDirection.Buy, SignalStrength.Strong);

        var confirmedResult = _manager.Process(
            confirmedSignal,
            null,
            confirmedSignal.GeneratedAtUtc);

        var weakSignal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak);

        var result = _manager.Process(
            weakSignal,
            confirmedResult.TrackingState,
            confirmedSignal.GeneratedAtUtc.AddMinutes(5));

        Assert.Null(result.Alert);
        Assert.Equal(AlertType.BuyConfirmed, result.TrackingState!.Type);
        Assert.Equal(confirmedResult.TrackingState!.CurrentAlertId, result.TrackingState.CurrentAlertId);
        Assert.Equal(confirmedResult.TrackingState.EpisodeStartedAtUtc, result.TrackingState.EpisodeStartedAtUtc);
        Assert.Equal(confirmedSignal.GeneratedAtUtc.AddMinutes(5), result.TrackingState.LastEvaluatedAtUtc);
    }

    [Fact]
    public void Process_BuyChangesToSell_StartsNewEpisode()
    {
        var buySignal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak);

        var buyResult = _manager.Process(
            buySignal,
            null,
            buySignal.GeneratedAtUtc);

        var sellSignal = CreateSignal(SignalDirection.Sell, SignalStrength.Weak);

        var sellResult = _manager.Process(
            sellSignal,
            buyResult.TrackingState,
            buySignal.GeneratedAtUtc.AddMinutes(5));

        Assert.NotNull(sellResult.Alert);
        Assert.Equal(AlertType.SellWarning, sellResult.Alert.Type);

        Assert.NotEqual(
            buyResult.TrackingState!.CurrentEpisodeId,
            sellResult.TrackingState!.CurrentEpisodeId);
    }

    [Fact]
    public void Process_FirstWeakSellSignal_CreatesSellWarning()
    {
        var signal = CreateSignal(SignalDirection.Sell, SignalStrength.Weak);

        var result = _manager.Process(signal, null, signal.GeneratedAtUtc);

        Assert.NotNull(result.Alert);
        Assert.Equal(AlertType.SellWarning, result.Alert.Type);
        Assert.Equal(AlertStatus.Active, result.Alert.Status);
    }

    [Fact]
    public void Process_NoSignal_ClearsCurrentEpisode()
    {
        var signal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak);
        var firstResult = _manager.Process(signal, null, signal.GeneratedAtUtc);

        var result = _manager.Process(null, firstResult.TrackingState, signal.GeneratedAtUtc.AddMinutes(5));

        Assert.Null(result.Alert);
        Assert.Null(result.TrackingState);
    }

    [Fact]
    public void Process_DifferentTradingPair_StartsNewEpisode()
    {
        var firstSignal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak);
        var firstResult = _manager.Process(firstSignal, null, firstSignal.GeneratedAtUtc);

        var secondSignal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak) with
        {
            Pair = new TradingPair
            {
                BaseAsset = "ZEC",
                QuoteAsset = "USDT"
            }
        };

        var secondResult = _manager.Process(secondSignal, firstResult.TrackingState, firstSignal.GeneratedAtUtc.AddMinutes(5));

        Assert.NotNull(secondResult.Alert);
        Assert.Equal(secondSignal.Pair, secondResult.Alert.Pair);

        Assert.NotEqual(firstResult.TrackingState!.CurrentEpisodeId, secondResult.TrackingState!.CurrentEpisodeId);
    }

    [Fact]
    public void Process_DifferentInterval_StartsNewEpisode()
    {
        var firstSignal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak);

        var firstResult = _manager.Process(firstSignal, null, firstSignal.GeneratedAtUtc);

        var secondSignal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak) with
        {
            Interval = CandleInterval.OneHour
        };

        var secondResult = _manager.Process(secondSignal, firstResult.TrackingState, firstSignal.GeneratedAtUtc.AddMinutes(5));

        Assert.NotNull(secondResult.Alert);
        Assert.Equal(CandleInterval.OneHour, secondResult.Alert.Interval);
        Assert.NotEqual(firstResult.TrackingState!.CurrentEpisodeId, secondResult.TrackingState!.CurrentEpisodeId);
    }

    [Fact]
    public void Process_BuyEpisodeChangesToStrongSell_CreatesSellReversal()
    {
        var buySignal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak);

        var buyResult = _manager.Process(buySignal, null, buySignal.GeneratedAtUtc);

        var sellSignal = CreateSignal(SignalDirection.Sell, SignalStrength.Strong);

        var sellResult = _manager.Process(sellSignal, buyResult.TrackingState, buySignal.GeneratedAtUtc.AddMinutes(5));

        Assert.NotNull(sellResult.Alert);
        Assert.Equal(AlertType.SellReversal, sellResult.Alert.Type);
        Assert.Equal(AlertStatus.Confirmed, sellResult.Alert.Status);

        Assert.NotEqual(buyResult.TrackingState!.CurrentEpisodeId, sellResult.TrackingState!.CurrentEpisodeId);
    }

    [Fact]
    public void Process_SellEpisodeChangesToStrongBuy_CreatesBuyReversal()
    {
        var sellSignal = CreateSignal(SignalDirection.Sell, SignalStrength.Weak);

        var sellResult = _manager.Process(sellSignal, null, sellSignal.GeneratedAtUtc);

        var buySignal = CreateSignal(SignalDirection.Buy, SignalStrength.Strong);

        var buyResult = _manager.Process(buySignal, sellResult.TrackingState, sellSignal.GeneratedAtUtc.AddMinutes(5));

        Assert.NotNull(buyResult.Alert);
        Assert.Equal(AlertType.BuyReversal, buyResult.Alert.Type);
        Assert.Equal(AlertStatus.Confirmed, buyResult.Alert.Status);

        Assert.NotEqual(sellResult.TrackingState!.CurrentEpisodeId, buyResult.TrackingState!.CurrentEpisodeId);
    }

    [Fact]
    public void Process_RepeatedSellReversal_DoesNotCreateDuplicateAlert()
    {
        var buySignal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak);

        var buyResult = _manager.Process(buySignal, null, buySignal.GeneratedAtUtc);

        var sellSignal = CreateSignal(SignalDirection.Sell, SignalStrength.Strong);

        var reversalResult = _manager.Process(sellSignal, buyResult.TrackingState, buySignal.GeneratedAtUtc.AddMinutes(5));

        var repeatedResult = _manager.Process(sellSignal, reversalResult.TrackingState, buySignal.GeneratedAtUtc.AddMinutes(10));

        Assert.NotNull(reversalResult.Alert);
        Assert.Equal(AlertType.SellReversal, reversalResult.Alert.Type);

        Assert.Null(repeatedResult.Alert);
        Assert.Equal(reversalResult.TrackingState!.CurrentEpisodeId, repeatedResult.TrackingState!.CurrentEpisodeId);
        Assert.Equal(reversalResult.TrackingState.CurrentAlertId, repeatedResult.TrackingState.CurrentAlertId);
    }

    [Fact]
    public void Process_SellReversalDowngradesToWeakSell_DoesNotCreateWarning()
    {
        var buySignal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak);

        var buyResult = _manager.Process(buySignal, null, buySignal.GeneratedAtUtc);

        var sellSignal = CreateSignal(SignalDirection.Sell, SignalStrength.Strong);

        var reversalResult = _manager.Process(sellSignal, buyResult.TrackingState, buySignal.GeneratedAtUtc.AddMinutes(5));

        var weakSellSignal = CreateSignal(SignalDirection.Sell, SignalStrength.Weak);

        var result = _manager.Process(weakSellSignal, reversalResult.TrackingState, buySignal.GeneratedAtUtc.AddMinutes(10));

        Assert.NotNull(reversalResult.Alert);
        Assert.Equal(AlertType.SellReversal, reversalResult.Alert.Type);
        Assert.Equal(AlertStatus.Confirmed, reversalResult.Alert.Status);

        Assert.Null(result.Alert);
        Assert.Equal(AlertType.SellReversal, result.TrackingState!.Type);
        Assert.Equal(reversalResult.TrackingState!.CurrentAlertId, result.TrackingState.CurrentAlertId);
    }

    [Fact]
    public void Process_SameDirectionSignalBefore24Hours_DoesNotCreateNewEpisode()
    {
        var signal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak);
        var firstResult = _manager.Process(signal, null, signal.GeneratedAtUtc);

        var evaluatedAt = signal.GeneratedAtUtc.AddHours(23).AddMinutes(59);
        var result = _manager.Process(signal, firstResult.TrackingState, evaluatedAt);

        Assert.Null(result.Alert);
        Assert.Equal(firstResult.TrackingState!.CurrentEpisodeId, result.TrackingState!.CurrentEpisodeId);
        Assert.Equal(firstResult.TrackingState.EpisodeStartedAtUtc, result.TrackingState.EpisodeStartedAtUtc);
        Assert.Equal(evaluatedAt, result.TrackingState.LastEvaluatedAtUtc);
    }

    [Fact]
    public void Process_SameDirectionSignalAfter24Hours_StartsNewEpisode()
    {
        var signal = CreateSignal(SignalDirection.Buy, SignalStrength.Weak);
        var firstResult = _manager.Process(signal, null, signal.GeneratedAtUtc);

        var evaluatedAt = signal.GeneratedAtUtc.AddHours(24);
        var result = _manager.Process(signal, firstResult.TrackingState, evaluatedAt);

        Assert.NotNull(result.Alert);
        Assert.Equal(AlertType.BuyWarning, result.Alert.Type);

        Assert.NotEqual(firstResult.TrackingState!.CurrentEpisodeId, result.TrackingState!.CurrentEpisodeId);
        Assert.Equal(evaluatedAt, result.TrackingState!.EpisodeStartedAtUtc);
        Assert.Equal(evaluatedAt, result.TrackingState.LastEvaluatedAtUtc);
    }

    private static TradeSignal CreateSignal(SignalDirection direction, SignalStrength strength)
    {
        return new TradeSignal
        {
            Pair = new TradingPair
            {
                BaseAsset = "DASH",
                QuoteAsset = "USDT"
            },
            Interval = CandleInterval.FourHours,
            Direction = direction,
            Strength = strength,
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TriggerPrice = 100m
        };
    }
}
