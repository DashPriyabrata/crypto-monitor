using Azure;
using Azure.Data.Tables;
using CryptoMonitor.Analysis.Notifications.Interfaces;
using CryptoMonitor.Domain.Notifications;

namespace CryptoMonitor.Infrastructure.Storage.Repositories;

public sealed class DailyNotificationBudgetRepository(TableClient tableClient) : IDailyNotificationBudgetRepository
{
    private const string PartitionKey = "DailyNotificationBudget";
    private const int MaximumAttempts = 5;

    public async Task<DailyNotificationBudgetState?> GetAsync(DateOnly dateUtc, CancellationToken cancellationToken = default)
    {
        var rowKey = GetRowKey(dateUtc);

        var response = await tableClient.GetEntityIfExistsAsync<TableEntity>(PartitionKey, rowKey, cancellationToken: cancellationToken);

        if (!response.HasValue || response.Value is null)
            return null;

        return MapToState(response.Value);
    }

    public async Task<DailyNotificationBudgetState?> TryConsumeAsync(DateOnly dateUtc, int dailyLimit, DateTimeOffset consumedAtUtc, 
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(dailyLimit);

        var rowKey = GetRowKey(dateUtc);

        for (var attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var response = await tableClient.GetEntityIfExistsAsync<TableEntity>(PartitionKey, rowKey, cancellationToken: cancellationToken);

            // No budget row exists yet. Try to create it with the first
            // notification already consumed.
            if (!response.HasValue || response.Value is null)
            {
                var newState = new DailyNotificationBudgetState
                {
                    DateUtc = dateUtc,
                    OrdinaryNotificationsSent = 1,
                    DailyLimit = dailyLimit,
                    LastUpdatedAtUtc = consumedAtUtc
                };

                try
                {
                    await tableClient.AddEntityAsync(CreateEntity(newState), cancellationToken);

                    return newState;
                }
                catch (RequestFailedException exception) when (exception.Status == 409)
                {
                    // Another execution created the row. Reload it.
                    continue;
                }
            }

            var existingEntity = response.Value;
            var existingState = MapToState(existingEntity);

            if (existingState.OrdinaryNotificationsSent >= dailyLimit)
                return null;

            var updatedState = existingState with
            {
                OrdinaryNotificationsSent = existingState.OrdinaryNotificationsSent + 1,
                DailyLimit = dailyLimit,
                LastUpdatedAtUtc = consumedAtUtc
            };

            try
            {
                await tableClient.UpdateEntityAsync(CreateEntity(updatedState), existingEntity.ETag, TableUpdateMode.Replace, cancellationToken);

                return updatedState;
            }
            catch (RequestFailedException exception) when (exception.Status is 404 or 412)
            {
                // The row was deleted or changed by another execution.
                // Reload and retry using the latest state.
            }
        }

        throw new InvalidOperationException("Could not update the daily notification budget because of repeated concurrency conflicts.");
    }

    private static TableEntity CreateEntity(DailyNotificationBudgetState state)
    {
        return new TableEntity(PartitionKey, GetRowKey(state.DateUtc))
        {
            ["DateUtc"] = state.DateUtc.ToString("yyyyMMdd"),
            ["OrdinaryNotificationsSent"] = state.OrdinaryNotificationsSent,
            ["DailyLimit"] = state.DailyLimit,
            ["LastUpdatedAtUtc"] = state.LastUpdatedAtUtc
        };
    }

    private static DailyNotificationBudgetState MapToState(TableEntity entity)
    {
        return new DailyNotificationBudgetState
        {
            DateUtc = DateOnly.ParseExact(entity.GetString("DateUtc")!, "yyyyMMdd"),
            OrdinaryNotificationsSent = entity.GetInt32("OrdinaryNotificationsSent") ?? 0,
            DailyLimit = entity.GetInt32("DailyLimit") ?? 0,
            LastUpdatedAtUtc = GetDateTimeOffset(entity, "LastUpdatedAtUtc")
                ?? throw new InvalidOperationException("The stored daily notification budget has no valid update timestamp.")
        };
    }

    private static DateTimeOffset? GetDateTimeOffset(TableEntity entity, string propertyName)
    {
        if (!entity.TryGetValue(propertyName, out var value))
            return null;

        return value switch
        {
            DateTimeOffset dateTimeOffset => dateTimeOffset,
            DateTime dateTime => new DateTimeOffset(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)),
            _ => null
        };
    }

    private static string GetRowKey(DateOnly dateUtc)
    {
        return dateUtc.ToString("yyyyMMdd");
    }
}
