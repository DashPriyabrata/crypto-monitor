using CryptoMonitor.Domain.Enums;

namespace CryptoMonitor.Domain.Evidence;

public sealed record SignalEvidence
{
    public required EvidenceType Type { get; init; }

    public required EvidenceAssessment Assessment { get; init; }

    public required string Description { get; init; }

    public decimal? ObservedValue { get; init; }

    public DateTimeOffset ObservedAtUtc { get; init; }
}