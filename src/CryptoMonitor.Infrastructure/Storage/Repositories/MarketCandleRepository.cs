using Azure.Data.Tables;
using CryptoMonitor.Analysis.MarketData.Interfaces;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.MarketData;
using CryptoMonitor.Domain.Trading;
using CryptoMonitor.Infrastructure.Storage.Mappers;

namespace CryptoMonitor.Infrastructure.Storage.Repositories;

public sealed class MarketCandleRepository(TableClient tableClient) : IMarketCandleRepository
{
    public async Task UpsertAsync(MarketCandle candle, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(candle);

        var entity = MarketCandleMapper.ToEntity(candle);

        await tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace, cancellationToken);
    }

    public async Task<IReadOnlyList<MarketCandle>> GetLatestAsync(TradingPair pair, CandleInterval interval, int count,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pair);

        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "Count must be greater than zero.");
        }

        var partitionKey = $"{pair.Symbol}_{GetIntervalKey(interval)}";

        var candles = new List<MarketCandle>(count);

        await foreach (var entity in tableClient.QueryAsync<Storage.Entities.MarketCandleEntity>(
            filter: TableClient.CreateQueryFilter($"PartitionKey eq {partitionKey}"),
            maxPerPage: count,
            cancellationToken: cancellationToken))
        {
            candles.Add(MarketCandleMapper.ToDomain(entity));

            if (candles.Count >= count)
            {
                break;
            }
        }

        // Azure Table Storage returns RowKeys in ascending order.
        // With inverted timestamps, this means newest candles first.
        candles.Reverse();

        return candles;
    }

    public async Task<DateTimeOffset?> GetLatestOpenTimeAsync(TradingPair pair, CandleInterval interval, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pair);

        var partitionKey = $"{pair.Symbol}_{GetIntervalKey(interval)}";

        await foreach (var entity in tableClient.QueryAsync<Storage.Entities.MarketCandleEntity>(
            filter: TableClient.CreateQueryFilter($"PartitionKey eq {partitionKey}"),
            maxPerPage: 1,
            cancellationToken: cancellationToken))
        {
            return entity.OpenTimeUtc;
        }

        return null;
    }

    private static string GetIntervalKey(CandleInterval interval) => interval switch
    {
        CandleInterval.FiveMinutes => "5m",
        CandleInterval.FifteenMinutes => "15m",
        CandleInterval.OneHour => "1h",
        CandleInterval.FourHours => "4h",
        CandleInterval.OneDay => "1d",
        _ => throw new ArgumentOutOfRangeException(nameof(interval), interval, "Unsupported candle interval.")
    };
}
