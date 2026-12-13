using CryptoMonitor.Analysis.Alerts.Interfaces;
using CryptoMonitor.Analysis.Exceptions;
using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Analysis.Alerts.Services;

public sealed class SignalPersistenceService(
    ISignalCandidateStateRepository candidateStateRepository) : ISignalPersistenceService
{
    private const int RequiredConsecutiveEvaluations = 3;
    private const int MaximumAttempts = 3;

    public async Task<TradeSignal?> ProcessAsync(TradeSignal? signal, TradingPair pair, CandleInterval interval, DateTimeOffset evaluatedAtUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pair);

        for (int attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var storedState = await candidateStateRepository.GetAsync(pair, interval, cancellationToken);

                // No signal: remove any pending candidate.
                if (signal is null)
                {
                    if (storedState is not null)
                    {
                        await candidateStateRepository.DeleteAsync(pair, interval, storedState.Version, cancellationToken);
                    }

                    return null;
                }

                // Priority signals bypass persistence.
                if (signal.Strength != SignalStrength.Weak)
                {
                    if (storedState is not null)
                    {
                        await candidateStateRepository.DeleteAsync(pair, interval, storedState.Version, cancellationToken);
                    }

                    return signal;
                }

                // Direction change: delete the previous candidate before creating a new one.
                if (storedState is not null && storedState.State.Direction != signal.Direction)
                {
                    await candidateStateRepository.DeleteAsync(pair, interval, storedState.Version, cancellationToken);

                    var newCandidate = CreateCandidateState(signal, pair, interval, null, evaluatedAtUtc);

                    await candidateStateRepository.SaveAsync(newCandidate, null, cancellationToken);

                    return null;
                }

                var candidateState = CreateCandidateState(signal, pair, interval, storedState?.State, evaluatedAtUtc);

                if (candidateState.ConsecutiveEvaluations >= RequiredConsecutiveEvaluations)
                {
                    if (storedState is not null)
                    {
                        await candidateStateRepository.DeleteAsync(pair, interval, storedState.Version, cancellationToken);
                    }

                    return signal;
                }

                await candidateStateRepository.SaveAsync(candidateState, storedState?.Version, cancellationToken);

                return null;
            }
            catch (SignalCandidateStateConcurrencyException)
            {
                if (attempt == MaximumAttempts)
                {
                    throw new InvalidOperationException("Signal persistence exceeded the maximum retry attempts.");
                }

                await Task.Delay(TimeSpan.FromMilliseconds(50 * attempt), cancellationToken);
            }
        }

        throw new InvalidOperationException("Signal persistence exceeded the maximum retry attempts.");
    }

    private static SignalCandidateState CreateCandidateState(TradeSignal signal, TradingPair pair, CandleInterval interval, 
        SignalCandidateState? existingState, DateTimeOffset evaluatedAtUtc)
    {
        var isSameDirection = existingState?.Direction == signal.Direction;

        var consecutiveEvaluations = isSameDirection ? Math.Min(existingState!.ConsecutiveEvaluations + 1, RequiredConsecutiveEvaluations) : 1;

        return new SignalCandidateState
        {
            Pair = pair,
            Interval = interval,
            Direction = signal.Direction,
            ConsecutiveEvaluations = consecutiveEvaluations,
            FirstEvaluatedAtUtc = isSameDirection
                ? existingState!.FirstEvaluatedAtUtc
                : evaluatedAtUtc,
            LastEvaluatedAtUtc = evaluatedAtUtc
        };
    }
}
