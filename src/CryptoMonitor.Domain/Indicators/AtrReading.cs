namespace CryptoMonitor.Domain.Indicators;

public sealed record AtrReading
{
    public required int Period { get; init; }

    public decimal? TrueRange { get; init; }

    public decimal? Atr { get; init; }

    public decimal? AtrPercent { get; init; }
}