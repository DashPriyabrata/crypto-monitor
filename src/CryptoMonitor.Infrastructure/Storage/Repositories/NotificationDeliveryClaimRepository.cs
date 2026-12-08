using Azure;
using Azure.Data.Tables;
using CryptoMonitor.Analysis.Notifications.Interfaces;
using CryptoMonitor.Domain.Notifications;

namespace CryptoMonitor.Infrastructure.Storage.Repositories;

public sealed class NotificationDeliveryClaimRepository(TableClient tableClient) : INotificationDeliveryClaimRepository
{
    private const string PartitionKey = "NotificationDeliveryClaims";
    private const int MaximumAttempts = 3;

    public async Task<NotificationDeliveryClaim?> TryClaimAsync(Guid alertId, DateTimeOffset claimedAtUtc, TimeSpan leaseDuration,
        CancellationToken cancellationToken = default)
    {
        if (alertId == Guid.Empty)
        {
            throw new ArgumentException("Alert ID cannot be empty.", nameof(alertId));
        }

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(leaseDuration, TimeSpan.Zero);

        var rowKey = alertId.ToString("N");

        for (var attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var response = await tableClient.GetEntityIfExistsAsync<TableEntity>(PartitionKey, rowKey, cancellationToken: cancellationToken);

            if (!response.HasValue || response.Value is null)
            {
                var claim = CreateClaim(alertId, claimedAtUtc, leaseDuration);
                var entity = CreateEntity(claim);

                try
                {
                    await tableClient.AddEntityAsync(entity, cancellationToken);

                    return claim;
                }
                catch (RequestFailedException exception) when (exception.Status == 409 && attempt < MaximumAttempts)
                {
                    continue;
                }
            }

            var existingEntity = response.Value;

            // A delivered alert must never be claimed again.
            if (GetBoolean(existingEntity, "IsDelivered"))
            {
                return null;
            }

            var existingExpiry = GetDateTimeOffset(existingEntity, "ExpiresAtUtc");

            // Another execution still owns a valid claim.
            if (existingExpiry is not null && existingExpiry.Value > claimedAtUtc)
            {
                return null;
            }

            // The previous claim has expired. Take it over
            // using its current ETag.
            var newClaim = CreateClaim(alertId, claimedAtUtc, leaseDuration);

            var replacementEntity = CreateEntity(newClaim);

            try
            {
                await tableClient.UpdateEntityAsync(replacementEntity, existingEntity.ETag, TableUpdateMode.Replace, cancellationToken);

                return newClaim;
            }
            catch (RequestFailedException exception) when (exception.Status is 404 or 412 && attempt < MaximumAttempts)
            {
                // The entity changed or disappeared.
                // Reload and try again.
            }
        }

        return null;
    }

    public async Task<bool> MarkDeliveredAsync(NotificationDeliveryClaim claim, DateTimeOffset deliveredAtUtc, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(claim);

        var response = await tableClient.GetEntityIfExistsAsync<TableEntity>(PartitionKey, claim.AlertId.ToString("N"), cancellationToken: cancellationToken);

        if (!response.HasValue || response.Value is null)
        {
            return false;
        }

        var entity = response.Value;

        if (!OwnsClaim(entity, claim))
        {
            return false;
        }

        var expiresAtUtc = GetDateTimeOffset(entity, "ExpiresAtUtc");

        if (expiresAtUtc is null || expiresAtUtc <= deliveredAtUtc)
        {
            return false;
        }

        entity["IsDelivered"] = true;
        entity["DeliveredAtUtc"] = deliveredAtUtc;

        // Retain the delivery record permanently.
        entity["ClaimToken"] = claim.ClaimToken.ToString("N");

        try
        {
            await tableClient.UpdateEntityAsync(entity, entity.ETag, TableUpdateMode.Replace, cancellationToken);

            return true;
        }
        catch (RequestFailedException exception) when (exception.Status is 404 or 412)
        {
            return false;
        }
    }

    public async Task ReleaseAsync(NotificationDeliveryClaim claim, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(claim);

        var response = await tableClient.GetEntityIfExistsAsync<TableEntity>(PartitionKey, claim.AlertId.ToString("N"), cancellationToken: cancellationToken);

        if (!response.HasValue || response.Value is null)
        {
            return;
        }

        var entity = response.Value;

        if (!OwnsClaim(entity, claim) || GetBoolean(entity, "IsDelivered"))
        {
            return;
        }

        try
        {
            await tableClient.DeleteEntityAsync(PartitionKey, claim.AlertId.ToString("N"), entity.ETag, cancellationToken);
        }
        catch (RequestFailedException exception) when (exception.Status is 404 or 412)
        {
            // The claim was already removed or changed.
        }
    }

    private static NotificationDeliveryClaim CreateClaim(Guid alertId, DateTimeOffset claimedAtUtc, TimeSpan leaseDuration)
    {
        return new NotificationDeliveryClaim
        {
            AlertId = alertId,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = claimedAtUtc,
            ExpiresAtUtc = claimedAtUtc.Add(leaseDuration)
        };
    }

    private static TableEntity CreateEntity(NotificationDeliveryClaim claim)
    {
        return new TableEntity(PartitionKey, claim.AlertId.ToString("N"))
        {
            ["ClaimToken"] = claim.ClaimToken.ToString("N"),
            ["ClaimedAtUtc"] = claim.ClaimedAtUtc,
            ["ExpiresAtUtc"] = claim.ExpiresAtUtc,
            ["IsDelivered"] = false,
            ["DeliveredAtUtc"] = null
        };
    }

    private static bool OwnsClaim(TableEntity entity, NotificationDeliveryClaim claim)
    {
        var storedToken = entity.GetString("ClaimToken");

        return Guid.TryParse(storedToken, out var token) && token == claim.ClaimToken && !GetBoolean(entity, "IsDelivered");
    }

    private static bool GetBoolean(TableEntity entity, string propertyName)
    {
        return entity.TryGetValue(propertyName, out var value) && value is bool result && result;
    }

    private static DateTimeOffset? GetDateTimeOffset(TableEntity entity, string propertyName)
    {
        if (!entity.TryGetValue(propertyName, out var value))
        {
            return null;
        }

        return value switch
        {
            DateTimeOffset dateTimeOffset => dateTimeOffset,
            DateTime dateTime => new DateTimeOffset(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)),
            _ => null
        };
    }
}
