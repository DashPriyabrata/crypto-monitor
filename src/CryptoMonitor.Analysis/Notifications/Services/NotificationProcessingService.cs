using CryptoMonitor.Analysis.Alerts.Interfaces;
using CryptoMonitor.Analysis.Notifications.Interfaces;
using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Notifications;
using CryptoMonitor.Domain.Trading;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

namespace CryptoMonitor.Analysis.Notifications.Services;

public sealed class NotificationProcessingService(
    INotificationPolicy notificationPolicy,
    IPairNotificationStateRepository pairNotificationStateRepository,
    IPairNotificationClaimRepository pairNotificationClaimRepository,
    IDailyNotificationBudgetRepository dailyNotificationBudgetRepository,
    INotificationDeliveryClaimRepository deliveryClaimRepository,
    ITelegramNotificationSender telegramNotificationSender,
    IAlertTrackingStateRepository alertTrackingStateRepository,
    ILogger<NotificationProcessingService> logger,
    IOptions<NotificationOptions> options)
    : INotificationProcessingService
{
    private readonly NotificationOptions _options = options.Value;

    public async Task<NotificationProcessingResult> ProcessAsync(MarketAlert alert, string message, DateTimeOffset evaluatedAtUtc,
    CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(alert);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        var pairClaim = await pairNotificationClaimRepository.TryClaimAsync(
            alert.Pair,
            evaluatedAtUtc,
            TimeSpan.FromMinutes(_options.PairNotificationLeaseMinutes),
            cancellationToken);

        if (pairClaim is null)
        {
            return new NotificationProcessingResult
            {
                Status = NotificationProcessingStatus.PairNotificationClaimUnavailable,
                IsPriority = false,
                Reason = "Another execution is currently processing notifications for this trading pair."
            };
        }

        try
        {
            var deliveryResult = await TryDeliverNotificationAsync(alert, message, evaluatedAtUtc, cancellationToken);

            if (deliveryResult.Status == NotificationProcessingStatus.DeliveryOutcomeUnknown && !deliveryResult.IsPriority)
            {
                await TryUpdatePairCooldownAsync(alert.Pair, DateTimeOffset.UtcNow);
            }

            if (deliveryResult.DeliveredAtUtc is not { } deliveredAtUtc)
                return deliveryResult;

            // Telegram has already accepted the message.
            // Attempt remaining state updates even if the caller cancelled.
            var stateUpdateResult = await UpdateNotificationStateAsync(alert, deliveryResult.IsPriority, deliveredAtUtc, CancellationToken.None);

            // Preserve the original result if delivery-state persistence failed.
            if (!deliveryResult.IsDelivered)
                return deliveryResult;

            return stateUpdateResult;
        }
        finally
        {
            try
            {
                await pairNotificationClaimRepository.ReleaseAsync(pairClaim, CancellationToken.None);
            }
            // Release failure is logged for operational investigation.
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Failed to release notification processing claim for {BaseAsset}/{QuoteAsset}. Claim token: {ClaimToken}",
                    alert.Pair.BaseAsset,
                    alert.Pair.QuoteAsset,
                    pairClaim.ClaimToken);
            }
        }
    }

    private async Task<NotificationProcessingResult> TryDeliverNotificationAsync(MarketAlert alert, string message, DateTimeOffset evaluatedAtUtc,
        CancellationToken cancellationToken)
    {
        var pairState = await pairNotificationStateRepository.GetAsync(alert.Pair, cancellationToken);

        var currentDateUtc = DateOnly.FromDateTime(evaluatedAtUtc.UtcDateTime);

        var dailyBudgetState = await dailyNotificationBudgetRepository.GetAsync(currentDateUtc, cancellationToken);

        var policyResult = notificationPolicy.Evaluate(alert, pairState, dailyBudgetState, evaluatedAtUtc);

        if (!policyResult.IsAllowed)
        {
            return new NotificationProcessingResult
            {
                Status = NotificationProcessingStatus.PolicyBlocked,
                IsPriority = policyResult.IsPriority,
                Reason = policyResult.Reason
            };
        }

        var deliveryClaim = await deliveryClaimRepository.TryClaimAsync(alert.Id, evaluatedAtUtc,
            TimeSpan.FromMinutes(_options.DeliveryClaimLeaseMinutes),
            cancellationToken);

        if (deliveryClaim is null)
        {
            return new NotificationProcessingResult
            {
                Status = NotificationProcessingStatus.DeliveryClaimUnavailable,
                IsPriority = policyResult.IsPriority,
                Reason = "A delivery claim is unavailable or the alert was already delivered."
            };
        }

        if (!policyResult.IsPriority)
        {
            var consumedBudget = await dailyNotificationBudgetRepository.TryConsumeAsync(
                currentDateUtc,
                _options.DailyOrdinaryLimit,
                evaluatedAtUtc,
                cancellationToken);

            if (consumedBudget is null)
            {
                await deliveryClaimRepository.ReleaseAsync(deliveryClaim, cancellationToken);

                return new NotificationProcessingResult
                {
                    Status = NotificationProcessingStatus.DailyBudgetExhausted,
                    IsPriority = false,
                    Reason = "The daily ordinary notification budget is exhausted."
                };
            }
        }

        try
        {
            await telegramNotificationSender.SendAsync(message, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Delivery may have reached Telegram before cancellation.
            // Retain the delivery claim until its lease expires.
            if (!policyResult.IsPriority)
            {
                await TryUpdatePairCooldownAsync(alert.Pair, DateTimeOffset.UtcNow);
            }

            throw;
        }
        catch (Exception exception)
        {
            // The delivery outcome is uncertain. Retain the delivery claim
            // to prevent an immediate retry.
            return new NotificationProcessingResult
            {
                Status = NotificationProcessingStatus.DeliveryOutcomeUnknown,
                IsPriority = policyResult.IsPriority,
                Reason = exception.Message
            };
        }

        var deliveredAtUtc = DateTimeOffset.UtcNow;

        try
        {
            var markedDelivered = await deliveryClaimRepository.MarkDeliveredAsync(deliveryClaim, deliveredAtUtc,CancellationToken.None);

            if (!markedDelivered)
            {
                logger.LogError("Telegram delivery succeeded, but the delivery claim could not be marked as delivered for alert {AlertId}.", alert.Id);

                return new NotificationProcessingResult
                {
                    Status = NotificationProcessingStatus.StateUpdateFailed,
                    IsPriority = policyResult.IsPriority,
                    DeliveredAtUtc = deliveredAtUtc,
                    Reason = "Telegram delivery succeeded, but the delivery claim could not be marked as delivered."
                };
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception,
                "Telegram delivery succeeded, but updating the delivery claim failed for alert {AlertId}.",
                alert.Id);

            return new NotificationProcessingResult
            {
                Status = NotificationProcessingStatus.StateUpdateFailed,
                IsPriority = policyResult.IsPriority,
                DeliveredAtUtc = deliveredAtUtc,
                Reason = "Telegram delivery succeeded, but updating the delivery claim failed."
            };
        }

        return new NotificationProcessingResult
        {
            Status = NotificationProcessingStatus.Delivered,
            IsPriority = policyResult.IsPriority,
            DeliveredAtUtc = deliveredAtUtc,
            Reason = "Telegram notification delivered successfully."
        };
    }

    private async Task<NotificationProcessingResult> UpdateNotificationStateAsync(MarketAlert alert, bool isPriority, DateTimeOffset notificationAtUtc,
        CancellationToken cancellationToken)
    {
        var failures = new List<string>();

        // Update pair cooldown independently.
        if (!isPriority)
        {
            try
            {
                await UpdatePairCooldownAsync(alert.Pair, notificationAtUtc, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Failed to update ordinary notification cooldown for {BaseAsset}/{QuoteAsset}.",
                    alert.Pair.BaseAsset,
                    alert.Pair.QuoteAsset);

                failures.Add("Failed to update ordinary notification cooldown.");
            }
        }

        // Update alert tracking state independently.
        try
        {
            var storedTrackingState = await alertTrackingStateRepository.GetAsync(alert.Pair, alert.Interval, cancellationToken);

            if (storedTrackingState is null)
            {
                failures.Add("Alert tracking state could not be found.");
            }
            else
            {
                var updatedTrackingState = storedTrackingState.State with
                {
                    HasNotifiedCurrentEpisode = true
                };

                await alertTrackingStateRepository.SaveAsync(updatedTrackingState, storedTrackingState.Version, cancellationToken);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Failed to update alert tracking state for {BaseAsset}/{QuoteAsset}.",
                alert.Pair.BaseAsset,
                alert.Pair.QuoteAsset);

            failures.Add("Failed to update alert tracking state.");
        }

        if (failures.Count > 0)
        {
            return new NotificationProcessingResult
            {
                Status = NotificationProcessingStatus.StateUpdateFailed,
                IsPriority = isPriority,
                DeliveredAtUtc = notificationAtUtc,
                Reason = string.Join(" ", failures)
            };
        }

        return new NotificationProcessingResult
        {
            Status = NotificationProcessingStatus.Delivered,
            IsPriority = isPriority,
            DeliveredAtUtc = notificationAtUtc,
            Reason = "Telegram notification delivered successfully."
        };
    }

    private Task UpdatePairCooldownAsync(TradingPair pair, DateTimeOffset notificationAtUtc, CancellationToken cancellationToken)
    {
        var updatedPairState = new PairNotificationState
        {
            Pair = pair,
            LastOrdinaryNotificationAtUtc = notificationAtUtc,
            OrdinaryCooldownUntilUtc = notificationAtUtc.AddMinutes(_options.OrdinaryCooldownMinutes)
        };

        return pairNotificationStateRepository.SaveAsync(updatedPairState, cancellationToken);
    }

    private async Task TryUpdatePairCooldownAsync(TradingPair pair, DateTimeOffset notificationAtUtc)
    {
        try
        {
            await UpdatePairCooldownAsync(pair, notificationAtUtc, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Failed to update ordinary notification cooldown for {BaseAsset}/{QuoteAsset}.",
                pair.BaseAsset,
                pair.QuoteAsset);
        }
    }
}
