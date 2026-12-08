using CryptoMonitor.Domain.Alerts;

namespace CryptoMonitor.Analysis.Alerts;

public sealed record StoredAlertTrackingState
{
    public required AlertTrackingState State { get; init; }

    public required string Version { get; init; }
}