using CryptoMonitor.Domain.Alerts;

namespace CryptoMonitor.Analysis.Alerts;

public sealed record StoredSignalCandidateState
{
    public required SignalCandidateState State { get; init; }

    public required string Version { get; init; }
}