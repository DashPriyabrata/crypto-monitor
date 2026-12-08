using CryptoMonitor.Domain.Alerts;

namespace CryptoMonitor.Analysis.Alerts;

public sealed record AlertManagementResult
{
    public MarketAlert? Alert { get; init; }

    public AlertTrackingState? TrackingState { get; init; }
}