using CryptoMonitor.Analysis.Alerts;
using CryptoMonitor.Analysis.Alerts.Interfaces;
using CryptoMonitor.Analysis.Alerts.Services;
using CryptoMonitor.Analysis.Exceptions;
using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;
using Moq;

namespace CryptoMonitor.Tests.Alerts;

public sealed class SignalPersistenceServiceTests
{
    private static readonly TradingPair Pair = new()
    {
        BaseAsset = "DASH",
        QuoteAsset = "USDT"
    };

    private const CandleInterval Interval = CandleInterval.FourHours;

    private static readonly DateTimeOffset EvaluatedAtUtc = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<ISignalCandidateStateRepository> _repository = new();

    private SignalPersistenceService CreateService()
    {
        return new SignalPersistenceService(_repository.Object);
    }

    [Fact]
    public async Task ProcessAsync_FirstWeakEvaluation_SavesCandidateAndReturnsNull()
    {
        SignalCandidateState? savedState = null;

        _repository.Setup(x => x.GetAsync(Pair, Interval, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StoredSignalCandidateState?)null);

        _repository.Setup(x => x.SaveAsync(It.IsAny<SignalCandidateState>(), null, It.IsAny<CancellationToken>()))
            .Callback<SignalCandidateState, string?, CancellationToken>((state, _, _) => savedState = state)
            .Returns(Task.CompletedTask);

        var signal = CreateSignal();

        var result = await CreateService().ProcessAsync(signal, Pair, Interval, EvaluatedAtUtc);

        Assert.Null(result);
        Assert.NotNull(savedState);
        Assert.Equal(SignalDirection.Buy, savedState.Direction);
        Assert.Equal(1, savedState.ConsecutiveEvaluations);
        Assert.Equal(EvaluatedAtUtc, savedState.FirstEvaluatedAtUtc);
        Assert.Equal(EvaluatedAtUtc, savedState.LastEvaluatedAtUtc);
    }

    [Fact]
    public async Task ProcessAsync_SecondWeakEvaluation_SavesCandidateAndReturnsNull()
    {
        SignalCandidateState? savedState = null;

        var existingState = CreateCandidateState(SignalDirection.Buy, 1, EvaluatedAtUtc.AddMinutes(-5));

        _repository.Setup(x => x.GetAsync(Pair, Interval, It.IsAny<CancellationToken>())).ReturnsAsync(CreateStoredState(existingState));

        _repository
            .Setup(x => x.SaveAsync(It.IsAny<SignalCandidateState>(), "version-1", It.IsAny<CancellationToken>()))
            .Callback<SignalCandidateState, string?, CancellationToken>((state, _, _) => savedState = state)
            .Returns(Task.CompletedTask);

        var result = await CreateService().ProcessAsync(CreateSignal(), Pair, Interval, EvaluatedAtUtc);

        Assert.Null(result);
        Assert.NotNull(savedState);
        Assert.Equal(2, savedState.ConsecutiveEvaluations);
        Assert.Equal(existingState.FirstEvaluatedAtUtc, savedState.FirstEvaluatedAtUtc);
        Assert.Equal(EvaluatedAtUtc, savedState.LastEvaluatedAtUtc);
    }

    [Fact]
    public async Task ProcessAsync_ThirdWeakEvaluation_DeletesCandidateAndReturnsSignal()
    {
        var existingState = CreateCandidateState(SignalDirection.Buy, 2, EvaluatedAtUtc.AddMinutes(-10));

        _repository.Setup(x => x.GetAsync(Pair, Interval, It.IsAny<CancellationToken>())).ReturnsAsync(CreateStoredState(existingState));
        _repository.Setup(x => x.DeleteAsync(Pair, Interval, "version-1", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var signal = CreateSignal();

        var result = await CreateService().ProcessAsync(signal, Pair, Interval, EvaluatedAtUtc);

        Assert.Same(signal, result);

        _repository.Verify(x => x.DeleteAsync(Pair, Interval, "version-1", It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(x => x.SaveAsync(It.IsAny<SignalCandidateState>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcessAsync_AfterCandidateReleased_StartsNewCandidateAtOne()
    {
        var existingState = CreateCandidateState(SignalDirection.Buy, 3, EvaluatedAtUtc.AddMinutes(-15));

        _repository
            .SetupSequence(x => x.GetAsync(Pair, Interval, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateStoredState(existingState))
            .ReturnsAsync((StoredSignalCandidateState?)null);

        _repository.Setup(x => x.DeleteAsync(Pair, Interval, "version-1", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        SignalCandidateState? savedState = null;

        _repository
            .Setup(x => x.SaveAsync(It.IsAny<SignalCandidateState>(), null, It.IsAny<CancellationToken>()))
            .Callback<SignalCandidateState, string?, CancellationToken>((state, _, _) => savedState = state)
            .Returns(Task.CompletedTask);

        var signal = CreateSignal();
        var service = CreateService();

        var firstResult = await service.ProcessAsync(signal, Pair, Interval, EvaluatedAtUtc);
        var secondResult = await service.ProcessAsync(signal, Pair, Interval, EvaluatedAtUtc.AddMinutes(5));

        Assert.Same(signal, firstResult);
        Assert.Null(secondResult);

        _repository.Verify(x => x.DeleteAsync(Pair, Interval, "version-1", It.IsAny<CancellationToken>()), Times.Once);

        Assert.NotNull(savedState);
        Assert.Equal(1, savedState.ConsecutiveEvaluations);
    }

    [Fact]
    public async Task ProcessAsync_DirectionChanges_ReplacesCandidateAndResetsCount()
    {
        // Arrange
        var existingState = CreateCandidateState(SignalDirection.Buy, 2, EvaluatedAtUtc.AddMinutes(-10));

        _repository.Setup(x => x.GetAsync(Pair, Interval, It.IsAny<CancellationToken>())).ReturnsAsync(CreateStoredState(existingState));

        SignalCandidateState? savedState = null;

        _repository
            .Setup(x => x.SaveAsync(It.IsAny<SignalCandidateState>(), null, It.IsAny<CancellationToken>()))
            .Callback<SignalCandidateState, string?, CancellationToken>((state, _, _) => savedState = state)
            .Returns(Task.CompletedTask);

        // Act
        var signal = CreateSignal(SignalDirection.Sell);
        var result = await CreateService().ProcessAsync(signal, Pair, Interval, EvaluatedAtUtc);

        // Assert
        _repository.Verify(x => x.DeleteAsync(Pair, Interval, "version-1", It.IsAny<CancellationToken>()), Times.Once);

        Assert.Null(result);
        Assert.NotNull(savedState);
        Assert.Equal(SignalDirection.Sell, savedState.Direction);
        Assert.Equal(1, savedState.ConsecutiveEvaluations);
        Assert.Equal(EvaluatedAtUtc, savedState.FirstEvaluatedAtUtc);
        Assert.Equal(EvaluatedAtUtc, savedState.LastEvaluatedAtUtc);
    }

    [Fact]
    public async Task ProcessAsync_NoSignal_DeletesExistingCandidate()
    {
        var existingState = CreateCandidateState(SignalDirection.Buy, 2, EvaluatedAtUtc.AddMinutes(-10));

        _repository.Setup(x => x.GetAsync(Pair, Interval, It.IsAny<CancellationToken>())).ReturnsAsync(CreateStoredState(existingState));
        _repository.Setup(x => x.DeleteAsync(Pair, Interval, "version-1", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var result = await CreateService().ProcessAsync(null, Pair, Interval, EvaluatedAtUtc);

        Assert.Null(result);

        _repository.Verify(x => x.DeleteAsync(Pair, Interval, "version-1", It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(x => x.SaveAsync(It.IsAny<SignalCandidateState>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(SignalStrength.Moderate)]
    [InlineData(SignalStrength.Strong)]
    public async Task ProcessAsync_PrioritySignal_DeletesCandidateAndReturnsSignal(SignalStrength strength)
    {
        var existingState = CreateCandidateState(SignalDirection.Buy, 2, EvaluatedAtUtc.AddMinutes(-10));

        _repository.Setup(x => x.GetAsync(Pair, Interval, It.IsAny<CancellationToken>())).ReturnsAsync(CreateStoredState(existingState));
        _repository.Setup(x => x.DeleteAsync(Pair, Interval, "version-1", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var signal = CreateSignal(strength: strength);
        var result = await CreateService().ProcessAsync(signal, Pair, Interval, EvaluatedAtUtc);

        Assert.Same(signal, result);

        _repository.Verify(x => x.DeleteAsync(Pair, Interval, "version-1", It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(x => x.SaveAsync(It.IsAny<SignalCandidateState>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }


    [Fact]
    public async Task ProcessAsync_SaveConflict_ReloadsStateAndRetries()
    {
        var initialState = CreateCandidateState(SignalDirection.Buy, 1, EvaluatedAtUtc.AddMinutes(-5));
        var latestState = CreateCandidateState(SignalDirection.Buy, 2, EvaluatedAtUtc.AddMinutes(-10));

        _repository
            .SetupSequence(x => x.GetAsync(Pair, Interval, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateStoredState(initialState))
            .ReturnsAsync(CreateStoredState(latestState));

        _repository.SetupSequence(x => x.SaveAsync(It.IsAny<SignalCandidateState>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new SignalCandidateStateConcurrencyException("Simulated candidate state concurrency conflict.", new Exception("Simulated storage conflict.")))
            .Returns(Task.CompletedTask);

        var signal = CreateSignal();
        var result = await CreateService().ProcessAsync(signal, Pair, Interval, EvaluatedAtUtc);

        Assert.Same(signal, result);

        _repository.Verify(x => x.DeleteAsync(Pair, Interval, "version-1", It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(x => x.GetAsync(Pair, Interval, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task ProcessAsync_DirectionChange_SaveConflict_ReloadsStateAndRetries()
    {
        var existingState = CreateCandidateState(SignalDirection.Buy, 2, EvaluatedAtUtc.AddMinutes(-10));
        var latestState = CreateCandidateState(SignalDirection.Sell, 1, EvaluatedAtUtc.AddMinutes(-5));

        _repository
            .SetupSequence(x => x.GetAsync(Pair, Interval, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateStoredState(existingState))
            .ReturnsAsync(new StoredSignalCandidateState
            {
                State = latestState,
                Version = "version-2"
            });

        _repository.Setup(x => x.DeleteAsync(Pair, Interval, "version-1", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        _repository
            .SetupSequence(x => x.SaveAsync(It.IsAny<SignalCandidateState>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new SignalCandidateStateConcurrencyException("Simulated candidate state concurrency conflict.",
                new Exception("Simulated storage conflict.")))
            .Returns(Task.CompletedTask);

        var signal = CreateSignal(SignalDirection.Sell);

        var result = await CreateService().ProcessAsync(signal, Pair, Interval, EvaluatedAtUtc);

        Assert.Null(result);

        _repository.Verify(x => x.DeleteAsync(Pair, Interval, "version-1", It.IsAny<CancellationToken>()), Times.Once);

        _repository.Verify(
            x => x.SaveAsync(
                It.Is<SignalCandidateState>(state => state.Direction == SignalDirection.Sell && state.ConsecutiveEvaluations == 1),
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _repository.Verify(
            x => x.SaveAsync(
                It.Is<SignalCandidateState>(state => state.Direction == SignalDirection.Sell && state.ConsecutiveEvaluations == 2),
                "version-2",
                It.IsAny<CancellationToken>()),
            Times.Once);

        _repository.Verify(x => x.GetAsync(Pair, Interval, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    private static TradeSignal CreateSignal(SignalDirection direction = SignalDirection.Buy, SignalStrength strength = SignalStrength.Weak)
    {
        return new TradeSignal
        {
            Pair = Pair,
            Interval = Interval,
            Direction = direction,
            Strength = strength,
            GeneratedAtUtc = EvaluatedAtUtc,
            TriggerPrice = 100m
        };
    }

    private static SignalCandidateState CreateCandidateState(SignalDirection direction, int consecutiveEvaluations, DateTimeOffset firstEvaluatedAtUtc)
    {
        return new SignalCandidateState
        {
            Pair = Pair,
            Interval = Interval,
            Direction = direction,
            ConsecutiveEvaluations = consecutiveEvaluations,
            FirstEvaluatedAtUtc = firstEvaluatedAtUtc,
            LastEvaluatedAtUtc = firstEvaluatedAtUtc
        };
    }

    private static StoredSignalCandidateState CreateStoredState(SignalCandidateState state)
    {
        return new StoredSignalCandidateState
        {
            State = state,
            Version = "version-1"
        };
    }
}
