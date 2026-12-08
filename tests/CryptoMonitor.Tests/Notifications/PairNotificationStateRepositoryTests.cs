using Azure.Data.Tables;
using CryptoMonitor.Domain.Notifications;
using CryptoMonitor.Domain.Trading;
using CryptoMonitor.Infrastructure.Notifications.Repositories;

namespace CryptoMonitor.Tests.Notifications;

public class PairNotificationStateRepositoryTests : IDisposable
{
    private readonly TableClient _tableClient;
    private readonly PairNotificationStateRepository _repository;

    public PairNotificationStateRepositoryTests()
    {
        var connectionString = "UseDevelopmentStorage=true";
        var tableName = $"PairNotificationStates{Guid.NewGuid():N}";

        _tableClient = new TableClient(connectionString, tableName);
        _tableClient.CreateIfNotExists();

        _repository = new PairNotificationStateRepository(_tableClient);
    }

    [Fact]
    public async Task SaveAsync_ThenGetAsync_ReturnsSavedState()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;

        var state = new PairNotificationState
        {
            Pair = new TradingPair
            {
                BaseAsset = "ZEC",
                QuoteAsset = "USDT"
            },
            LastOrdinaryNotificationAtUtc = now,
            OrdinaryCooldownUntilUtc = now.AddMinutes(30)
        };

        // Act
        await _repository.SaveAsync(state);

        var result = await _repository.GetAsync(state.Pair);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(state.Pair, result.Pair);
        Assert.Equal(state.LastOrdinaryNotificationAtUtc, result.LastOrdinaryNotificationAtUtc);
        Assert.Equal(state.OrdinaryCooldownUntilUtc, result.OrdinaryCooldownUntilUtc);
    }

    [Fact]
    public async Task GetAsync_StateDoesNotExist_ReturnsNull()
    {
        // Arrange
        var pair = new TradingPair
        {
            BaseAsset = "DASH",
            QuoteAsset = "USDT"
        };

        // Act
        var result = await _repository.GetAsync(pair);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task SaveAsync_StateAlreadyExists_UpdatesExistingState()
    {
        // Arrange
        var pair = new TradingPair
        {
            BaseAsset = "ZEC",
            QuoteAsset = "USDT"
        };

        var initialTime = DateTimeOffset.UtcNow;

        var initialState = new PairNotificationState
        {
            Pair = pair,
            LastOrdinaryNotificationAtUtc = initialTime,
            OrdinaryCooldownUntilUtc = initialTime.AddMinutes(30)
        };

        await _repository.SaveAsync(initialState);

        var updatedTime = initialTime.AddHours(1);

        var updatedState = new PairNotificationState
        {
            Pair = pair,
            LastOrdinaryNotificationAtUtc = updatedTime,
            OrdinaryCooldownUntilUtc = updatedTime.AddMinutes(30)
        };

        // Act
        await _repository.SaveAsync(updatedState);

        var result = await _repository.GetAsync(pair);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(updatedTime, result.LastOrdinaryNotificationAtUtc);
        Assert.Equal(updatedTime.AddMinutes(30), result.OrdinaryCooldownUntilUtc);
    }

    [Fact]
    public async Task GetAsync_PairSymbolsHaveDifferentCasing_ReturnsSavedState()
    {
        // Arrange
        var savedPair = new TradingPair
        {
            BaseAsset = "ZEC",
            QuoteAsset = "USDT"
        };

        var lookupPair = new TradingPair
        {
            BaseAsset = "zec",
            QuoteAsset = "usdt"
        };

        var state = new PairNotificationState
        {
            Pair = savedPair,
            LastOrdinaryNotificationAtUtc = DateTimeOffset.UtcNow,
            OrdinaryCooldownUntilUtc = DateTimeOffset.UtcNow.AddMinutes(30)
        };

        await _repository.SaveAsync(state);

        // Act
        var result = await _repository.GetAsync(lookupPair);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(state.LastOrdinaryNotificationAtUtc, result.LastOrdinaryNotificationAtUtc);
        Assert.Equal(state.OrdinaryCooldownUntilUtc, result.OrdinaryCooldownUntilUtc);
    }

    public void Dispose()
    {
        _tableClient.Delete();
    }
}
