namespace CryptoMonitor.Domain.Trading
{
    public sealed record TradingPair
    {
        public required string BaseAsset { get; init; }

        public required string QuoteAsset { get; init; }

        public string Symbol => $"{BaseAsset}{QuoteAsset}";
    }
}
