namespace CryptoMonitor.Domain.Indicators;

public sealed record PriceLevel
{
    public required decimal Price { get; init; }

    public required int TouchCount { get; init; }

    public DateTimeOffset? LastTestedAtUtc { get; init; }
}