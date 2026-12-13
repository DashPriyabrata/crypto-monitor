using CryptoMonitor.Analysis.Alerts.Interfaces;
using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Analysis.Alerts.Services;

public sealed class AlertManager : IAlertManager
{
    private static readonly TimeSpan MaximumEpisodeDuration = TimeSpan.FromHours(24);

    public AlertManagementResult Process(TradeSignal? signal, AlertTrackingState? currentState, DateTimeOffset evaluatedAtUtc)
    {
        if (currentState?.EpisodeStartedAtUtc is { } episodeStartedAtUtc && evaluatedAtUtc - episodeStartedAtUtc >= MaximumEpisodeDuration)
        {
            currentState = null;
        }

        // No signal means the current episode has ended.
        if (signal is null)
        {
            return new AlertManagementResult
            {
                Alert = null,
                TrackingState = null
            };
        }

        var isReversal = currentState?.CurrentEpisodeId is not null && currentState.Pair == signal.Pair && currentState.Interval == signal.Interval &&
                !IsSameDirection(currentState.Type, signal.Direction) && signal.Strength is SignalStrength.Moderate or SignalStrength.Strong;

        var alertType = isReversal ? GetReversalAlertType(signal.Direction) : GetAlertType(signal.Direction, signal.Strength);

        var sameEpisode =
            currentState?.CurrentEpisodeId is not null &&
            currentState.Pair == signal.Pair &&
            currentState.Interval == signal.Interval &&
            IsSameDirection(currentState.Type, signal.Direction);

        if (sameEpisode)
        {
            // Do not downgrade an already confirmed alert to a warning.
            if (IsConfirmed(currentState!.Type) || currentState.Type == alertType)
            {
                return new AlertManagementResult
                {
                    Alert = null,
                    TrackingState = currentState with
                    {
                        LastEvaluatedAtUtc = evaluatedAtUtc
                    }
                };
            }
        }

        var episodeId = sameEpisode ? currentState!.CurrentEpisodeId!.Value : Guid.NewGuid();

        var alert = new MarketAlert
        {
            Id = Guid.NewGuid(),
            Pair = signal.Pair,
            Interval = signal.Interval,
            Type = alertType,
            Strength = signal.Strength,
            Status = IsConfirmed(alertType) ? AlertStatus.Confirmed : AlertStatus.Active,
            GeneratedAtUtc = evaluatedAtUtc,
            TriggerPrice = signal.TriggerPrice,
            Setup = signal.Setup,
            Evidence = signal.Evidence
        };

        var trackingState = new AlertTrackingState
        {
            Pair = signal.Pair,
            Interval = signal.Interval,
            Type = alertType,
            CurrentEpisodeId = episodeId,
            CurrentAlertId = alert.Id,
            HasNotifiedCurrentEpisode = false,
            EpisodeStartedAtUtc = sameEpisode ? currentState!.EpisodeStartedAtUtc : evaluatedAtUtc,
            LastEvaluatedAtUtc = evaluatedAtUtc
        };

        return new AlertManagementResult
        {
            Alert = alert,
            TrackingState = trackingState
        };
    }

    private static AlertType GetAlertType(SignalDirection direction, SignalStrength strength)
    {
        return (direction, strength) switch
        {
            (SignalDirection.Buy, SignalStrength.Weak) => AlertType.BuyWarning,

            (SignalDirection.Buy, SignalStrength.Moderate or SignalStrength.Strong) => AlertType.BuyConfirmed,

            (SignalDirection.Sell, SignalStrength.Weak) => AlertType.SellWarning,

            (SignalDirection.Sell, SignalStrength.Moderate or SignalStrength.Strong) => AlertType.SellConfirmed,

            _ => throw new ArgumentOutOfRangeException(nameof(strength), strength, "Unsupported signal strength.")
        };
    }

    private static bool IsSameDirection(AlertType currentType, SignalDirection direction)
    {
        return direction == SignalDirection.Buy
            ? currentType is AlertType.BuyWarning
                or AlertType.BuyConfirmed
                or AlertType.BuyReversal
            : currentType is AlertType.SellWarning
                or AlertType.SellConfirmed
                or AlertType.SellReversal;
    }

    private static bool IsConfirmed(AlertType alertType)
    {
        return alertType is AlertType.BuyConfirmed or AlertType.SellConfirmed or AlertType.BuyReversal or AlertType.SellReversal;
    }

    private static AlertType GetReversalAlertType(SignalDirection direction)
    {
        return direction switch
        {
            SignalDirection.Buy => AlertType.BuyReversal,
            SignalDirection.Sell => AlertType.SellReversal,
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unsupported signal direction.")
        };
    }
}
