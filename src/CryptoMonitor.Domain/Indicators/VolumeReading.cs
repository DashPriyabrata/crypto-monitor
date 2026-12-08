namespace CryptoMonitor.Domain.Indicators;

public sealed record VolumeReading
{
    public required int Period { get; init; }

    public required decimal CurrentVolume { get; init; }

    public required decimal AverageVolume { get; init; }
}