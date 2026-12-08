namespace CryptoMonitor.Domain.Indicators;

public sealed record SupportResistanceReading
{
    public IReadOnlyList<PriceLevel> SupportLevels { get; init; } = [];

    public IReadOnlyList<PriceLevel> ResistanceLevels { get; init; } = [];
}