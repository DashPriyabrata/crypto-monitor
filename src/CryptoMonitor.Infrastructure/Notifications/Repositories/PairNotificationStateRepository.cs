using Azure;
using Azure.Data.Tables;
using CryptoMonitor.Analysis.Notifications.Interfaces;
using CryptoMonitor.Domain.Notifications;
using CryptoMonitor.Domain.Trading;
using CryptoMonitor.Infrastructure.Notifications.Entities;

namespace CryptoMonitor.Infrastructure.Notifications.Repositories;

public sealed class PairNotificationStateRepository(TableClient tableClient) : IPairNotificationStateRepository
{
    private const string PartitionKey = "PairNotificationStates";

    public async Task<PairNotificationState?> GetAsync(TradingPair pair, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pair);

        var rowKey = CreateRowKey(pair);

        try
        {
            var response = await tableClient.GetEntityAsync<PairNotificationStateEntity>(PartitionKey, rowKey, cancellationToken: cancellationToken);

            var entity = response.Value;

            return new PairNotificationState
            {
                Pair = new TradingPair
                {
                    BaseAsset = entity.BaseAsset,
                    QuoteAsset = entity.QuoteAsset
                },
                LastOrdinaryNotificationAtUtc = entity.LastOrdinaryNotificationAtUtc,
                OrdinaryCooldownUntilUtc = entity.OrdinaryCooldownUntilUtc
            };
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return null;
        }
    }

    public async Task SaveAsync(PairNotificationState state, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(state);

        var entity = new PairNotificationStateEntity
        {
            PartitionKey = PartitionKey,
            RowKey = CreateRowKey(state.Pair),
            BaseAsset = state.Pair.BaseAsset,
            QuoteAsset = state.Pair.QuoteAsset,
            LastOrdinaryNotificationAtUtc = state.LastOrdinaryNotificationAtUtc,
            OrdinaryCooldownUntilUtc = state.OrdinaryCooldownUntilUtc
        };

        await tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace, cancellationToken);
    }

    private static string CreateRowKey(TradingPair pair)
    {
        return $"{pair.BaseAsset.ToUpperInvariant()}_{pair.QuoteAsset.ToUpperInvariant()}";
    }
}
