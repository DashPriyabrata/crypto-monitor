namespace CryptoMonitor.Domain.Indicators;

public sealed record AdxReading
{
    public required int Period { get; init; }

    public decimal? Adx { get; init; }

    public decimal? PositiveDi { get; init; }

    public decimal? NegativeDi { get; init; }

    public decimal? Adxr { get; init; }
}