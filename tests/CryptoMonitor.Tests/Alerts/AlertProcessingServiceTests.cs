using CryptoMonitor.Analysis.Alerts;
using CryptoMonitor.Analysis.Alerts.Interfaces;
using CryptoMonitor.Analysis.Alerts.Services;
using CryptoMonitor.Analysis.Signals.Interfaces;
using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Tests.Alerts;

public sealed class AlertProcessingServiceTests
{
    [Fact]
    public async Task ProcessAsync_TrackingStateReturned_SavesState()
    {
        var signal = CreateSignal();
        var updatedState = CreateState();

        var signalGenerator = new FakeSignalGenerator(signal);
        var alertManager = new FakeAlertManager
        {
            Result = new AlertManagementResult
            {
                TrackingState = updatedState
            }
        };

        var repository = new FakeAlertTrackingStateRepository();
        var signalPersistenceService = new FakeSignalPersistenceService(signal);
        var service = new AlertProcessingService(signalGenerator, signalPersistenceService, alertManager, repository);

        var snapshot = CreateSnapshot();
        var evaluatedAt = DateTimeOffset.UtcNow;

        var result = await service.ProcessAsync(snapshot, evaluatedAt);

        Assert.Same(signal, signalGenerator.GeneratedSignal);
        Assert.Same(signal, alertManager.ReceivedSignal);
        Assert.Equal(evaluatedAt, alertManager.ReceivedEvaluatedAt);

        Assert.Same(updatedState, repository.SavedState);
        Assert.Null(repository.SavedExpectedVersion);
        Assert.False(repository.DeleteCalled);
        Assert.Same(updatedState, result.TrackingState);
    }

    [Fact]
    public async Task ProcessAsync_NoSignalAndExistingState_DeletesState()
    {
        var currentState = CreateState();
        var signalGenerator = new FakeSignalGenerator(null);

        var alertManager = new FakeAlertManager
        {
            Result = new AlertManagementResult()
        };

        var repository = new FakeAlertTrackingStateRepository
        {
            ExistingState = new StoredAlertTrackingState
            {
                State = currentState,
                Version = "test-etag"
            }
        };

        //var service = new AlertProcessingService(signalGenerator, alertManager, repository);
        var signalPersistenceService = new FakeSignalPersistenceService(null);
        var service = new AlertProcessingService(signalGenerator, signalPersistenceService, alertManager, repository);

        var snapshot = CreateSnapshot();

        await service.ProcessAsync(snapshot, DateTimeOffset.UtcNow);

        Assert.Null(alertManager.ReceivedSignal);
        Assert.Same(currentState, alertManager.ReceivedState);
        Assert.True(repository.DeleteCalled);
        Assert.Equal("test-etag", repository.DeletedExpectedVersion);
        Assert.Null(repository.SavedState);
    }

    [Fact]
    public async Task ProcessAsync_NoSignalAndNoExistingState_DoesNotDelete()
    {
        var signalGenerator = new FakeSignalGenerator(null);

        var alertManager = new FakeAlertManager
        {
            Result = new AlertManagementResult()
        };

        var repository = new FakeAlertTrackingStateRepository();

        //var service = new AlertProcessingService(signalGenerator, alertManager, repository);
        var signalPersistenceService = new FakeSignalPersistenceService(null);
        var service = new AlertProcessingService(signalGenerator, signalPersistenceService, alertManager, repository);

        await service.ProcessAsync(CreateSnapshot(), DateTimeOffset.UtcNow);

        Assert.False(repository.DeleteCalled);
        Assert.Null(repository.SavedState);
    }

    [Fact]
    public async Task ProcessAsync_ConcurrencyConflict_ReloadsStateAndSuppressesDuplicateAlert()
    {
        var signal = CreateSignal();
        var signalGenerator = new FakeSignalGenerator(signal);
        var signalPersistenceService = new FakeSignalPersistenceService(signal);
        var alertManager = new AlertManager();

        var repository = new FakeAlertTrackingStateRepository
        {
            SimulateConcurrentInsertOnNextSave = true
        };

        //var service = new AlertProcessingService(signalGenerator, alertManager, repository);
        var service = new AlertProcessingService(signalGenerator, signalPersistenceService, alertManager, repository);

        var result = await service.ProcessAsync(CreateSnapshot(), DateTimeOffset.UtcNow);

        Assert.Equal(2, repository.GetCallCount);
        Assert.Equal(2, repository.SaveCallCount);
        Assert.Equal(1, signalGenerator.GenerateCallCount);
        Assert.Equal(1, signalPersistenceService.ProcessCallCount);

        Assert.Null(result.Alert);
        Assert.NotNull(result.TrackingState);

        Assert.Equal(repository.ExistingState!.State.CurrentEpisodeId, result.TrackingState.CurrentEpisodeId);
        Assert.Equal("concurrent-etag", repository.LastSavedExpectedVersion);
    }

    [Fact]
    public async Task ProcessAsync_MaximumConcurrencyConflictsExceeded_ThrowsInvalidOperationException()
    {
        var signal = CreateSignal();

        var signalGenerator = new FakeSignalGenerator(signal);
        var signalPersistenceService = new FakeSignalPersistenceService(signal);

        var alertManager = new AlertManager();

        var repository = new FakeAlertTrackingStateRepository
        {
            SimulateConcurrencyConflictOnEverySave = true
        };

        var service = new AlertProcessingService(signalGenerator, signalPersistenceService, alertManager, repository);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.ProcessAsync(CreateSnapshot(), DateTimeOffset.UtcNow));

        Assert.Equal("Alert processing exceeded the maximum retry attempts.", exception.Message);

        Assert.Equal(3, repository.GetCallCount);
        Assert.Equal(3, repository.SaveCallCount);
        Assert.Equal(1, signalGenerator.GenerateCallCount);
    }

    [Fact]
    public async Task ProcessAsync_CancellationDuringRetryDelay_ThrowsOperationCanceledException()
    {
        using var cancellationTokenSource = new CancellationTokenSource();

        var signal = CreateSignal();

        var signalGenerator = new FakeSignalGenerator(signal);
        var signalPersistenceService = new FakeSignalPersistenceService(signal);
        var alertManager = new AlertManager();

        var repository = new FakeAlertTrackingStateRepository
        {
            SimulateConcurrentInsertOnNextSave = true,
            CancellationTokenSource = cancellationTokenSource
        };

        var service = new AlertProcessingService(signalGenerator, signalPersistenceService, alertManager, repository);

        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.ProcessAsync(CreateSnapshot(), DateTimeOffset.UtcNow, cancellationTokenSource.Token));

        Assert.Equal(1, repository.GetCallCount);
        Assert.Equal(1, repository.SaveCallCount);
        Assert.Equal(1, signalGenerator.GenerateCallCount);
    }


    [Fact]
    public async Task ProcessAsync_WeakSignalPendingPersistence_DoesNotModifyTrackingState()
    {
        var signal = CreateSignal();
        var signalGenerator = new FakeSignalGenerator(signal);
        var signalPersistenceService = new FakeSignalPersistenceService(null);
        var alertManager = new FakeAlertManager();
        var repository = new FakeAlertTrackingStateRepository
        {
            ExistingState = new StoredAlertTrackingState
            {
                State = CreateState(),
                Version = "test-etag"
            }
        };

        var service = new AlertProcessingService(signalGenerator, signalPersistenceService, alertManager, repository);

        var evaluatedAt = DateTimeOffset.UtcNow;
        var result = await service.ProcessAsync(CreateSnapshot(), evaluatedAt);

        Assert.Same(signal, signalGenerator.GeneratedSignal);
        Assert.Same(signal, signalPersistenceService.ReceivedSignal);
        Assert.Equal(1, signalPersistenceService.ProcessCallCount);
        Assert.Equal(0, alertManager.ProcessCallCount);

        Assert.Null(result.Alert);
        Assert.Null(result.TrackingState);

        Assert.Null(alertManager.ReceivedSignal);
        Assert.Null(alertManager.ReceivedState);

        Assert.Equal(0, repository.GetCallCount);
        Assert.Equal(0, repository.SaveCallCount);
        Assert.False(repository.DeleteCalled);
    }


    private static MarketIndicatorSnapshot CreateSnapshot()
    {
        return new MarketIndicatorSnapshot
        {
            Pair = new TradingPair
            {
                BaseAsset = "DASH",
                QuoteAsset = "USDT"
            },
            Interval = CandleInterval.FourHours,
            CandleCloseTimeUtc = DateTimeOffset.UtcNow,
            ClosePrice = 100m
        };
    }

    private static TradeSignal CreateSignal()
    {
        return new TradeSignal
        {
            Pair = new TradingPair
            {
                BaseAsset = "DASH",
                QuoteAsset = "USDT"
            },
            Interval = CandleInterval.FourHours,
            Direction = SignalDirection.Buy,
            Strength = SignalStrength.Weak,
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TriggerPrice = 100m
        };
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
            EpisodeStartedAtUtc = DateTimeOffset.UtcNow,
            LastEvaluatedAtUtc = DateTimeOffset.UtcNow
        };
    }

    private sealed class FakeSignalGenerator(TradeSignal? signal) : ISignalGenerator
    {
        public TradeSignal? GeneratedSignal { get; private set; }
        public int GenerateCallCount { get; private set; }

        public TradeSignal? Generate(MarketIndicatorSnapshot snapshot)
        {
            GenerateCallCount++;
            GeneratedSignal = signal;
            return signal;
        }
    }

    private sealed class FakeAlertManager : IAlertManager
    {
        public AlertManagementResult Result { get; init; } = new();

        public TradeSignal? ReceivedSignal { get; private set; }

        public AlertTrackingState? ReceivedState { get; private set; }

        public DateTimeOffset ReceivedEvaluatedAt { get; private set; }

        public int ProcessCallCount { get; private set; }

        public AlertManagementResult Process(TradeSignal? signal, AlertTrackingState? currentState, DateTimeOffset evaluatedAtUtc)
        {
            ReceivedSignal = signal;
            ReceivedState = currentState;
            ReceivedEvaluatedAt = evaluatedAtUtc;
            ProcessCallCount++;

            return Result;
        }
    }

    private sealed class FakeAlertTrackingStateRepository : IAlertTrackingStateRepository
    {
        public StoredAlertTrackingState? ExistingState { get; set; }

        public AlertTrackingState? SavedState { get; private set; }

        public string? SavedExpectedVersion { get; private set; }

        public string? LastSavedExpectedVersion { get; private set; }

        public bool DeleteCalled { get; private set; }

        public bool SimulateConcurrentInsertOnNextSave { get; set; }

        public int GetCallCount { get; private set; }

        public int SaveCallCount { get; private set; }

        public string? DeletedExpectedVersion { get; private set; }

        public bool SimulateConcurrencyConflictOnEverySave { get; set; }

        public CancellationTokenSource? CancellationTokenSource { get; set; }


        public Task<StoredAlertTrackingState?> GetAsync(TradingPair pair, CandleInterval interval, CancellationToken cancellationToken = default)
        {
            GetCallCount++;
            return Task.FromResult(ExistingState);
        }

        public Task SaveAsync(AlertTrackingState state, string? expectedVersion, CancellationToken cancellationToken = default)
        {
            SaveCallCount++;
            LastSavedExpectedVersion = expectedVersion;

            if (SimulateConcurrencyConflictOnEverySave)
            {
                throw new AlertTrackingStateConcurrencyException("Simulated persistent concurrency conflict.");
            }

            if (SimulateConcurrentInsertOnNextSave)
            {
                SimulateConcurrentInsertOnNextSave = false;

                ExistingState = new StoredAlertTrackingState
                {
                    State = state,
                    Version = "concurrent-etag"
                };

                CancellationTokenSource?.Cancel();

                throw new AlertTrackingStateConcurrencyException("Simulated concurrency conflict.");
            }

            SavedState = state;
            SavedExpectedVersion = expectedVersion;

            return Task.CompletedTask;
        }

        public Task DeleteAsync(TradingPair pair, CandleInterval interval, string expectedVersion, CancellationToken cancellationToken = default)
        {
            DeleteCalled = true;
            DeletedExpectedVersion = expectedVersion;

            return Task.CompletedTask;
        }
    }


    private sealed class FakeSignalPersistenceService(TradeSignal? processedSignal) : ISignalPersistenceService
    {
        public int ProcessCallCount { get; private set; }
        public TradeSignal? ReceivedSignal { get; private set; }
        public TradingPair? ReceivedPair { get; private set; }
        public CandleInterval ReceivedInterval { get; private set; }
        public DateTimeOffset ReceivedEvaluatedAt { get; private set; }

        public Task<TradeSignal?> ProcessAsync(TradeSignal? signal, TradingPair pair, CandleInterval interval, DateTimeOffset evaluatedAtUtc, 
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ProcessCallCount++;
            ReceivedSignal = signal;
            ReceivedPair = pair;
            ReceivedInterval = interval;
            ReceivedEvaluatedAt = evaluatedAtUtc;

            return Task.FromResult(processedSignal);
        }
    }

}
