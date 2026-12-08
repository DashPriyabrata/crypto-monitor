using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Analysis.Alerts.Interfaces;

public interface IAlertTrackingStateRepository
{
    Task<StoredAlertTrackingState?> GetAsync(TradingPair pair, CandleInterval interval, CancellationToken cancellationToken = default);

    Task SaveAsync(AlertTrackingState state, string? expectedVersion, CancellationToken cancellationToken = default);

    Task DeleteAsync(TradingPair pair, CandleInterval interval, string expectedVersion, CancellationToken cancellationToken = default);
}