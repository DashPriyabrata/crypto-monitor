namespace CryptoMonitor.Domain.Indicators;

public sealed record EmaReading
{
    public required int Period { get; init; }

    public required decimal Value { get; init; }
}