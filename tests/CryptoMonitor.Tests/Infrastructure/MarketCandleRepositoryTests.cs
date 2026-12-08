using Azure.Data.Tables;
using CryptoMonitor.Analysis.MarketData.Interfaces;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.MarketData;
using CryptoMonitor.Domain.Trading;
using CryptoMonitor.Infrastructure.Storage.Repositories;

namespace CryptoMonitor.Tests.Infrastructure;

public sealed class MarketCandleRepositoryTests : IDisposable
{
    private readonly TableClient _tableClient;
    private readonly IMarketCandleRepository _repository;

    public MarketCandleRepositoryTests()
    {
        var tableName = $"marketcandles{Guid.NewGuid():N}";

        _tableClient = new TableClient("UseDevelopmentStorage=true", tableName);
        _tableClient.CreateIfNotExists();

        _repository = new MarketCandleRepository(_tableClient);
    }

    [Fact]
    public async Task UpsertAsync_NewCandle_InsertsCandle()
    {
        var candle = CreateCandle(8);

        await _repository.UpsertAsync(candle);

        var result = await _repository.GetLatestAsync(candle.Pair, candle.Interval, 10);

        var storedCandle = Assert.Single(result);

        Assert.Equal(candle, storedCandle);
    }

    [Fact]
    public async Task UpsertAsync_ExistingCandle_UpdatesCandle()
    {
        var original = CreateCandle(8);

        await _repository.UpsertAsync(original);

        var updated = original with
        {
            Close = 130.50m,
            Volume = 15000m
        };

        await _repository.UpsertAsync(updated);

        var result = await _repository.GetLatestAsync(original.Pair, original.Interval, 10);

        var storedCandle = Assert.Single(result);

        Assert.Equal(130.50m, storedCandle.Close);
        Assert.Equal(15000m, storedCandle.Volume);
    }

    [Fact]
    public async Task GetLatestAsync_ReturnsLatestCandlesInChronologicalOrder()
    {
        var candle1 = CreateCandle(0);
        var candle2 = CreateCandle(4);
        var candle3 = CreateCandle(8);
        var candle4 = CreateCandle(12);

        // Insert in a deliberately non-chronological order.
        await _repository.UpsertAsync(candle3);
        await _repository.UpsertAsync(candle1);
        await _repository.UpsertAsync(candle4);
        await _repository.UpsertAsync(candle2);

        var result = await _repository.GetLatestAsync(candle1.Pair, candle1.Interval, 3);

        Assert.Equal(3, result.Count);

        Assert.Equal(
            [
                candle2.OpenTimeUtc,
                candle3.OpenTimeUtc,
                candle4.OpenTimeUtc
            ],
            result.Select(c => c.OpenTimeUtc).ToArray());
    }

    [Fact]
    public async Task GetLatestOpenTimeAsync_ExistingCandles_ReturnsNewestOpeningTime()
    {
        var candle1 = CreateCandle(0);
        var candle2 = CreateCandle(4);
        var candle3 = CreateCandle(8);

        await _repository.UpsertAsync(candle1);
        await _repository.UpsertAsync(candle3);
        await _repository.UpsertAsync(candle2);

        var result = await _repository.GetLatestOpenTimeAsync(candle1.Pair, candle1.Interval);

        Assert.Equal(candle3.OpenTimeUtc, result);
    }

    [Fact]
    public async Task GetLatestOpenTimeAsync_NoCandles_ReturnsNull()
    {
        var result = await _repository.GetLatestOpenTimeAsync(CreatePair(), CandleInterval.FourHours);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetLatestAsync_NoCandles_ReturnsEmptyCollection()
    {
        var result = await _repository.GetLatestAsync(CreatePair(), CandleInterval.FourHours, 100);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetLatestAsync_InvalidCount_ThrowsArgumentOutOfRangeException()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _repository.GetLatestAsync(CreatePair(), CandleInterval.FourHours, 0));
    }

    private static TradingPair CreatePair()
    {
        return new TradingPair
        {
            BaseAsset = "DASH",
            QuoteAsset = "USDT"
        };
    }

    private static MarketCandle CreateCandle(int hour)
    {
        var openTime = new DateTimeOffset(2026, 12, 3, hour, 0, 0, TimeSpan.Zero);

        return new MarketCandle
        {
            Pair = CreatePair(),
            Interval = CandleInterval.FourHours,
            OpenTimeUtc = openTime,
            CloseTimeUtc = openTime.AddHours(4).AddMilliseconds(-1),
            Open = 125m,
            High = 130m,
            Low = 120m,
            Close = 127m,
            Volume = 10000m,
            QuoteAssetVolume = 1250000m,
            NumberOfTrades = 1000,
            TakerBuyBaseVolume = 5000m,
            TakerBuyQuoteVolume = 625000m
        };
    }

    public void Dispose()
    {
        _tableClient.Delete();
    }
}
