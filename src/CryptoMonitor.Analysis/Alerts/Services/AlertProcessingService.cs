using CryptoMonitor.Analysis.Alerts.Interfaces;
using CryptoMonitor.Analysis.Signals.Interfaces;
using CryptoMonitor.Domain.Indicators;

namespace CryptoMonitor.Analysis.Alerts.Services;

public sealed class AlertProcessingService : IAlertProcessingService
{
    private const int MaximumAttempts = 3;

    private readonly ISignalGenerator _signalGenerator;
    private readonly IAlertManager _alertManager;
    private readonly IAlertTrackingStateRepository _trackingStateRepository;

    public AlertProcessingService(ISignalGenerator signalGenerator, IAlertManager alertManager, IAlertTrackingStateRepository trackingStateRepository)
    {
        _signalGenerator = signalGenerator;
        _alertManager = alertManager;
        _trackingStateRepository = trackingStateRepository;
    }

    public async Task<AlertManagementResult> ProcessAsync(MarketIndicatorSnapshot snapshot, DateTimeOffset evaluatedAtUtc, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var signal = _signalGenerator.Generate(snapshot);

        for (var attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var storedState = await _trackingStateRepository.GetAsync(snapshot.Pair, snapshot.Interval, cancellationToken);

            var result = _alertManager.Process(signal, storedState?.State, evaluatedAtUtc);

            try
            {
                if (result.TrackingState is not null)
                {
                    await _trackingStateRepository.SaveAsync(result.TrackingState, storedState?.Version, cancellationToken);
                }
                else if (storedState is not null)
                {
                    await _trackingStateRepository.DeleteAsync(snapshot.Pair, snapshot.Interval, storedState.Version, cancellationToken);
                }

                return result;
            }
            catch (AlertTrackingStateConcurrencyException)
            {
                if (attempt == MaximumAttempts)
                {
                    throw new InvalidOperationException("Alert processing exceeded the maximum retry attempts.");
                }

                await Task.Delay(TimeSpan.FromMilliseconds(50 * attempt), cancellationToken);
            }
        }

        throw new InvalidOperationException("Alert processing exceeded the maximum retry attempts.");
    }
}
