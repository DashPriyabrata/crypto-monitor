using Azure;
using Azure.Data.Tables;
using CryptoMonitor.Analysis.Alerts;
using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;
using CryptoMonitor.Infrastructure.Storage.Repositories;

namespace CryptoMonitor.Tests.Infrastructure;

public sealed class AlertTrackingStateRepositoryTests : IDisposable
{
    private readonly TableClient _tableClient;
    private readonly AlertTrackingStateRepository _repository;

    public AlertTrackingStateRepositoryTests()
    {
        var connectionString = "UseDevelopmentStorage=true";
        var tableName = $"alerttracking{Guid.NewGuid():N}";

        _tableClient = new TableClient(connectionString, tableName);
        _tableClient.CreateIfNotExists();

        _repository = new AlertTrackingStateRepository(_tableClient);
    }

    [Fact]
    public async Task SaveAsync_ValidState_CanBeRetrieved()
    {
        var state = CreateState();

        await _repository.SaveAsync(state, expectedVersion: null);

        var result = await _repository.GetAsync(
            state.Pair,
            state.Interval);

        Assert.NotNull(result);
        Assert.Equal(state.Pair.BaseAsset, result.State.Pair.BaseAsset);
        Assert.Equal(state.Pair.QuoteAsset, result.State.Pair.QuoteAsset);
        Assert.Equal(state.Interval, result.State.Interval);
        Assert.Equal(state.Type, result.State.Type);
        Assert.Equal(state.CurrentEpisodeId, result.State.CurrentEpisodeId);
        Assert.Equal(state.CurrentAlertId, result.State.CurrentAlertId);
        Assert.Equal(
            state.HasNotifiedCurrentEpisode,
            result.State.HasNotifiedCurrentEpisode);
        Assert.Equal(
            state.EpisodeStartedAtUtc,
            result.State.EpisodeStartedAtUtc);
        Assert.Equal(
            state.LastEvaluatedAtUtc,
            result.State.LastEvaluatedAtUtc);

        Assert.False(string.IsNullOrWhiteSpace(result.Version));
    }

    [Fact]
    public async Task SaveAsync_ExistingState_UpdatesStoredState()
    {
        var state = CreateState();

        await _repository.SaveAsync(state, expectedVersion: null);

        var storedState = await _repository.GetAsync(
            state.Pair,
            state.Interval);

        Assert.NotNull(storedState);

        var updatedState = state with
        {
            HasNotifiedCurrentEpisode = true,
            LastEvaluatedAtUtc = state.LastEvaluatedAtUtc.AddMinutes(5)
        };

        await _repository.SaveAsync(
            updatedState,
            expectedVersion: storedState.Version);

        var result = await _repository.GetAsync(
            state.Pair,
            state.Interval);

        Assert.NotNull(result);
        Assert.True(result.State.HasNotifiedCurrentEpisode);
        Assert.Equal(
            updatedState.LastEvaluatedAtUtc,
            result.State.LastEvaluatedAtUtc);

        Assert.NotEqual(storedState.Version, result.Version);
    }

    [Fact]
    public async Task SaveAsync_StaleVersion_ThrowsConcurrencyException()
    {
        var state = CreateState();

        await _repository.SaveAsync(state, expectedVersion: null);

        var originalStoredState = await _repository.GetAsync(
            state.Pair,
            state.Interval);

        Assert.NotNull(originalStoredState);

        var firstUpdate = state with
        {
            HasNotifiedCurrentEpisode = true
        };

        await _repository.SaveAsync(
            firstUpdate,
            expectedVersion: originalStoredState.Version);

        var staleUpdate = state with
        {
            LastEvaluatedAtUtc = state.LastEvaluatedAtUtc.AddMinutes(10)
        };

        var exception = await Assert.ThrowsAsync<AlertTrackingStateConcurrencyException>(
            () => _repository.SaveAsync(staleUpdate, expectedVersion: originalStoredState.Version));

        Assert.IsType<RequestFailedException>(exception.InnerException);

        var innerException = (RequestFailedException)exception.InnerException!;
        Assert.Equal(412, innerException.Status);
    }

    [Fact]
    public async Task DeleteAsync_ExistingState_RemovesStoredState()
    {
        var state = CreateState();

        await _repository.SaveAsync(state, expectedVersion: null);

        var storedState = await _repository.GetAsync(
            state.Pair,
            state.Interval);

        Assert.NotNull(storedState);

        await _repository.DeleteAsync(
            state.Pair,
            state.Interval,
            expectedVersion: storedState.Version);

        var result = await _repository.GetAsync(
            state.Pair,
            state.Interval);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_NonExistingState_ReturnsNull()
    {
        var pair = new TradingPair
        {
            BaseAsset = "ZEC",
            QuoteAsset = "USDT"
        };

        var result = await _repository.GetAsync(
            pair,
            CandleInterval.FourHours);

        Assert.Null(result);
    }

    private static AlertTrackingState CreateState()
    {
        return new AlertTrackingState
        {
            Pair = new TradingPair
            {
                BaseAsset = "DASH",
                QuoteAsset = "USDT"
            },
            Interval = CandleInterval.FourHours,
            Type = AlertType.BuyWarning,
            CurrentEpisodeId = Guid.NewGuid(),
            CurrentAlertId = Guid.NewGuid(),
            HasNotifiedCurrentEpisode = false,
            EpisodeStartedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-10),
            LastEvaluatedAtUtc = DateTimeOffset.UtcNow
        };
    }

    public void Dispose()
    {
        _tableClient.Delete();
    }
}
