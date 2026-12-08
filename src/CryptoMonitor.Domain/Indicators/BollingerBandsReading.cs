namespace CryptoMonitor.Domain.Indicators;

public sealed record BollingerBandsReading
{
    public required int Period { get; init; }

    public decimal? MiddleBand { get; init; }

    public decimal? UpperBand { get; init; }

    public decimal? LowerBand { get; init; }

    public decimal? Width { get; init; }
}