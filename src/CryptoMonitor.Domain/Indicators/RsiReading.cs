namespace CryptoMonitor.Domain.Indicators;

public sealed record RsiReading
{
    public required int Period { get; init; }

    public required decimal Value { get; init; }
}