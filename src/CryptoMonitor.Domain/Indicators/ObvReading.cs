namespace CryptoMonitor.Domain.Indicators;

public sealed record ObvReading
{
    public decimal Value { get; init; }
}