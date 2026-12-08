using CryptoMonitor.Analysis.Notifications.Interfaces;
using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Notifications;
using Microsoft.Extensions.Options;

namespace CryptoMonitor.Analysis.Notifications.Services;

public sealed class NotificationPolicy : INotificationPolicy
{
    private readonly NotificationOptions _options;

    public NotificationPolicy(IOptions<NotificationOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;
    }

    public NotificationPolicyResult Evaluate(MarketAlert alert, PairNotificationState? pairState, DailyNotificationBudgetState? dailyBudgetState,
        DateTimeOffset evaluatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(alert);

        var isPriority = IsPriorityAlert(alert.Type);

        // Priority notifications bypass ordinary notification limits.
        if (isPriority)
        {
            return new NotificationPolicyResult
            {
                IsAllowed = true,
                IsPriority = true,
                Reason = "Priority notification."
            };
        }

        if (pairState is not null && pairState.Pair != alert.Pair)
        {
            throw new ArgumentException("Pair notification state does not match the alert pair.", nameof(pairState));
        }

        var cooldownUntilUtc = GetCooldownUntilUtc(pairState);

        if (cooldownUntilUtc is not null && evaluatedAtUtc < cooldownUntilUtc.Value)
        {
            return new NotificationPolicyResult
            {
                IsAllowed = false,
                IsPriority = false,
                Reason = "The pair's ordinary notification cooldown is active."
            };
        }

        var currentDateUtc = DateOnly.FromDateTime(evaluatedAtUtc.UtcDateTime);

        var ordinaryNotificationsSent = dailyBudgetState?.DateUtc == currentDateUtc ? dailyBudgetState.OrdinaryNotificationsSent : 0;

        if (ordinaryNotificationsSent >= _options.DailyOrdinaryLimit)
        {
            return new NotificationPolicyResult
            {
                IsAllowed = false,
                IsPriority = false,
                Reason = "The daily ordinary notification budget is exhausted."
            };
        }

        return new NotificationPolicyResult
        {
            IsAllowed = true,
            IsPriority = false,
            Reason = "Ordinary notification limits allow delivery."
        };
    }

    private DateTimeOffset? GetCooldownUntilUtc(PairNotificationState? pairState)
    {
        if (pairState is null)
            return null;

        if (pairState.OrdinaryCooldownUntilUtc is not null)
            return pairState.OrdinaryCooldownUntilUtc;

        return pairState.LastOrdinaryNotificationAtUtc?.AddMinutes(_options.OrdinaryCooldownMinutes);
    }

    private static bool IsPriorityAlert(AlertType alertType)
    {
        return alertType switch
        {
            AlertType.BuyConfirmed or AlertType.SellConfirmed or
            AlertType.BuyReversal or AlertType.SellReversal => true,
            AlertType.BuyWarning or AlertType.SellWarning => false,
            _ => throw new ArgumentOutOfRangeException(nameof(alertType), alertType, "Unsupported alert type.")
        };
    }
}
