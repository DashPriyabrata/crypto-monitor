using CryptoMonitor.Domain.Indicators;

namespace CryptoMonitor.Analysis.Alerts.Interfaces;

public interface IAlertProcessingService
{
    Task<AlertManagementResult> ProcessAsync(MarketIndicatorSnapshot snapshot, DateTimeOffset evaluatedAtUtc, CancellationToken cancellationToken = default);
}