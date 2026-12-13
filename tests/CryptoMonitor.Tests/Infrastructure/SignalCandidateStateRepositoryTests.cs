using Azure;
using Azure.Data.Tables;
using CryptoMonitor.Analysis.Exceptions;
using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;
using CryptoMonitor.Infrastructure.Storage.Repositories;

namespace CryptoMonitor.Tests.Infrastructure;

public sealed class SignalCandidateStateRepositoryTests : IDisposable
{
    private readonly TableClient _tableClient;
    private readonly SignalCandidateStateRepository _repository;

    public SignalCandidateStateRepositoryTests()
    {
        var connectionString = "UseDevelopmentStorage=true";
        var tableName = $"signalcandidate{Guid.NewGuid():N}";

        _tableClient = new TableClient(connectionString, tableName);
        _tableClient.CreateIfNotExists();

        _repository = new SignalCandidateStateRepository(_tableClient);
    }

    [Fact]
    public async Task SaveAsync_ValidState_CanBeRetrieved()
    {
        var state = CreateState();

        await _repository.SaveAsync(state, expectedVersion: null);

        var result = await _repository.GetAsync(state.Pair, state.Interval);

        Assert.NotNull(result);
        Assert.Equal(state.Pair.BaseAsset, result.State.Pair.BaseAsset);
        Assert.Equal(state.Pair.QuoteAsset, result.State.Pair.QuoteAsset);
        Assert.Equal(state.Interval, result.State.Interval);
        Assert.Equal(state.Direction, result.State.Direction);
        Assert.Equal(state.ConsecutiveEvaluations, result.State.ConsecutiveEvaluations);
        Assert.Equal(state.FirstEvaluatedAtUtc, result.State.FirstEvaluatedAtUtc);
        Assert.Equal(state.LastEvaluatedAtUtc, result.State.LastEvaluatedAtUtc);

        Assert.False(string.IsNullOrWhiteSpace(result.Version));
    }

    [Fact]
    public async Task SaveAsync_ExistingState_UpdatesStoredState()
    {
        var state = CreateState();

        await _repository.SaveAsync(state, expectedVersion: null);

        var storedState = await _repository.GetAsync(state.Pair, state.Interval);

        Assert.NotNull(storedState);

        var updatedState = state with
        {
            ConsecutiveEvaluations = 2,
            LastEvaluatedAtUtc = state.LastEvaluatedAtUtc.AddMinutes(5)
        };

        await _repository.SaveAsync(updatedState, expectedVersion: storedState.Version);

        var result = await _repository.GetAsync(state.Pair, state.Interval);

        Assert.NotNull(result);
        Assert.Equal(2, result.State.ConsecutiveEvaluations);
        Assert.Equal(updatedState.LastEvaluatedAtUtc, result.State.LastEvaluatedAtUtc);

        Assert.NotEqual(storedState.Version, result.Version);
    }

    [Fact]
    public async Task SaveAsync_StaleVersion_ThrowsConcurrencyException()
    {
        var state = CreateState();

        await _repository.SaveAsync(state, expectedVersion: null);

        var originalStoredState = await _repository.GetAsync(state.Pair, state.Interval);

        Assert.NotNull(originalStoredState);

        var firstUpdate = state with
        {
            ConsecutiveEvaluations = 2
        };

        await _repository.SaveAsync(firstUpdate, expectedVersion: originalStoredState.Version);

        var staleUpdate = state with
        {
            ConsecutiveEvaluations = 3
        };

        var exception = await Assert.ThrowsAsync<SignalCandidateStateConcurrencyException>(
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

        var storedState = await _repository.GetAsync(state.Pair, state.Interval);

        Assert.NotNull(storedState);

        await _repository.DeleteAsync(state.Pair, state.Interval, expectedVersion: storedState.Version);

        var result = await _repository.GetAsync(state.Pair, state.Interval);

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

        var result = await _repository.GetAsync(pair, CandleInterval.FourHours);

        Assert.Null(result);
    }

    private static SignalCandidateState CreateState()
    {
        return new SignalCandidateState
        {
            Pair = new TradingPair
            {
                BaseAsset = "DASH",
                QuoteAsset = "USDT"
            },
            Interval = CandleInterval.FourHours,
            Direction = SignalDirection.Buy,
            ConsecutiveEvaluations = 1,
            FirstEvaluatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-5),
            LastEvaluatedAtUtc = DateTimeOffset.UtcNow
        };
    }

    public void Dispose()
    {
        _tableClient.Delete();
    }
}
