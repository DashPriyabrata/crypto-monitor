using Azure;
using Azure.Data.Tables;
using CryptoMonitor.Analysis.Notifications.Interfaces;
using CryptoMonitor.Domain.Notifications;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Infrastructure.Notifications.Repositories;

public sealed class PairNotificationClaimRepository(TableClient tableClient) : IPairNotificationClaimRepository
{
    private const string PartitionKey = "PairNotificationClaims";
    private const int MaximumAttempts = 3;

    public async Task<PairNotificationClaim?> TryClaimAsync(TradingPair pair, DateTimeOffset claimedAtUtc, TimeSpan leaseDuration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pair);

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(leaseDuration, TimeSpan.Zero);

        var rowKey = GetRowKey(pair);

        for (var attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var response = await tableClient.GetEntityIfExistsAsync<TableEntity>(PartitionKey, rowKey, cancellationToken: cancellationToken);

            if (!response.HasValue || response.Value is null)
            {
                var claim = CreateClaim(pair, claimedAtUtc, leaseDuration);
                var entity = CreateEntity(claim);

                try
                {
                    await tableClient.AddEntityAsync(entity, cancellationToken);

                    return claim;
                }
                catch (RequestFailedException exception) when (exception.Status == 409)
                {
                    // Another execution inserted the claim.
                    // Reload and inspect its expiry.
                    continue;
                }
            }

            var existingEntity = response.Value;

            var existingExpiry = GetDateTimeOffset(existingEntity, "ExpiresAtUtc");

            // Another execution still owns a valid claim.
            if (existingExpiry is not null && existingExpiry.Value > claimedAtUtc)
            {
                return null;
            }

            // The previous claim has expired.
            // Take ownership using the current ETag.
            var newClaim = CreateClaim(pair, claimedAtUtc, leaseDuration);

            var replacementEntity = CreateEntity(newClaim);

            try
            {
                await tableClient.UpdateEntityAsync(replacementEntity, existingEntity.ETag, TableUpdateMode.Replace, cancellationToken);

                return newClaim;
            }
            catch (RequestFailedException exception)
                when (exception.Status is 404 or 412)
            {
                // The entity changed or disappeared.
                // Reload and retry.
            }
        }

        return null;
    }

    public async Task ReleaseAsync(PairNotificationClaim claim, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(claim);

        var rowKey = GetRowKey(claim.Pair);

        var response = await tableClient.GetEntityIfExistsAsync<TableEntity>(PartitionKey, rowKey, cancellationToken: cancellationToken);

        if (!response.HasValue || response.Value is null)
        {
            return;
        }

        var entity = response.Value;

        if (!OwnsClaim(entity, claim))
        {
            return;
        }

        try
        {
            await tableClient.DeleteEntityAsync(PartitionKey, rowKey, entity.ETag, cancellationToken);
        }
        catch (RequestFailedException exception)
            when (exception.Status is 404 or 412)
        {
            // The claim was already removed or replaced.
        }
    }

    private static PairNotificationClaim CreateClaim(TradingPair pair, DateTimeOffset claimedAtUtc, TimeSpan leaseDuration)
    {
        return new PairNotificationClaim
        {
            Pair = pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = claimedAtUtc,
            ExpiresAtUtc = claimedAtUtc.Add(leaseDuration)
        };
    }

    private static TableEntity CreateEntity(PairNotificationClaim claim)
    {
        return new TableEntity(PartitionKey, GetRowKey(claim.Pair))
        {
            ["BaseAsset"] = claim.Pair.BaseAsset,
            ["QuoteAsset"] = claim.Pair.QuoteAsset,
            ["ClaimToken"] = claim.ClaimToken.ToString("N"),
            ["ClaimedAtUtc"] = claim.ClaimedAtUtc,
            ["ExpiresAtUtc"] = claim.ExpiresAtUtc
        };
    }

    private static bool OwnsClaim(TableEntity entity, PairNotificationClaim claim)
    {
        var storedToken = entity.GetString("ClaimToken");

        return Guid.TryParse(storedToken, out var token) && token == claim.ClaimToken;
    }

    private static string GetRowKey(TradingPair pair)
    {
        return $"{pair.BaseAsset.ToUpperInvariant()}_{pair.QuoteAsset.ToUpperInvariant()}";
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
