namespace CryptoMonitor.Domain.Trading;

public sealed record TradeSetup
{
    public required decimal EntryPriceLow { get; init; }
    
    public required decimal EntryPriceHigh { get; init; }

    public required decimal StopLossPrice { get; init; }

    public required IReadOnlyList<decimal> TargetPrices { get; init; }

    public decimal? RiskRewardRatio { get; init; }
}
