using Azure;
using Azure.Data.Tables;
using CryptoMonitor.Analysis.Alerts;
using CryptoMonitor.Analysis.Alerts.Interfaces;
using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;
using CryptoMonitor.Infrastructure.Storage.Entities;

namespace CryptoMonitor.Infrastructure.Storage.Repositories;

public sealed class AlertTrackingStateRepository(TableClient tableClient) : IAlertTrackingStateRepository
{
    public async Task<StoredAlertTrackingState?> GetAsync(TradingPair pair, CandleInterval interval, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pair);

        var response = await tableClient.GetEntityIfExistsAsync<AlertTrackingStateEntity>(pair.Symbol, interval.ToString(), cancellationToken: cancellationToken);

        if (!response.HasValue || response.Value is null)
        {
            return null;
        }

        var entity = response.Value;

        var state = new AlertTrackingState
        {
            Pair = new TradingPair
            {
                BaseAsset = entity.BaseAsset,
                QuoteAsset = entity.QuoteAsset
            },
            Interval = ParseEnum<CandleInterval>(entity.Interval),
            Type = ParseEnum<AlertType>(entity.Type),
            CurrentEpisodeId = ParseGuid(entity.CurrentEpisodeId),
            CurrentAlertId = ParseGuid(entity.CurrentAlertId),
            HasNotifiedCurrentEpisode = entity.HasNotifiedCurrentEpisode,
            EpisodeStartedAtUtc = entity.EpisodeStartedAtUtc,
            LastEvaluatedAtUtc = entity.LastEvaluatedAtUtc
        };

        return new StoredAlertTrackingState
        {
            State = state,
            Version = entity.ETag.ToString()
        };
    }

    public async Task SaveAsync(AlertTrackingState state, string? expectedVersion, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(state.Pair);

        var entity = new AlertTrackingStateEntity
        {
            PartitionKey = state.Pair.Symbol,
            RowKey = state.Interval.ToString(),
            BaseAsset = state.Pair.BaseAsset,
            QuoteAsset = state.Pair.QuoteAsset,
            Interval = state.Interval.ToString(),
            Type = state.Type.ToString(),
            CurrentEpisodeId = state.CurrentEpisodeId?.ToString(),
            CurrentAlertId = state.CurrentAlertId?.ToString(),
            HasNotifiedCurrentEpisode = state.HasNotifiedCurrentEpisode,
            EpisodeStartedAtUtc = state.EpisodeStartedAtUtc,
            LastEvaluatedAtUtc = state.LastEvaluatedAtUtc
        };

        if (expectedVersion is null)
        {
            await ExecuteWithConcurrencyHandlingAsync(async () => await tableClient.AddEntityAsync(entity, cancellationToken));

            return;
        }

        await ExecuteWithConcurrencyHandlingAsync(
            async () => await tableClient.UpdateEntityAsync(entity, new ETag(expectedVersion), TableUpdateMode.Replace, cancellationToken));
    }

    public async Task DeleteAsync(
        TradingPair pair,
        CandleInterval interval,
        string expectedVersion,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pair);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedVersion);

        await ExecuteWithConcurrencyHandlingAsync(
            async () => await tableClient.DeleteEntityAsync(pair.Symbol, interval.ToString(), new ETag(expectedVersion), cancellationToken));
    }

    private static async Task ExecuteWithConcurrencyHandlingAsync(Func<Task> operation)
    {
        try
        {
            await operation();
        }
        catch (RequestFailedException exception) when (exception.Status is 404 or 409 or 412)
        {
            throw new AlertTrackingStateConcurrencyException("Alert tracking state changed during processing. Reload the state and retry.", exception);
        }
    }

    private static Guid? ParseGuid(string? value) => Guid.TryParse(value, out var result) ? result : null;

    private static TEnum ParseEnum<TEnum>(string value) where TEnum : struct, Enum
    {
        if (Enum.TryParse<TEnum>(value, out var result))
        {
            return result;
        }

        throw new InvalidOperationException($"Stored value '{value}' is not a valid {typeof(TEnum).Name}.");
    }
}
