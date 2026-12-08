using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Domain.Analysis;

public sealed record MarketAnalysisSnapshot
{
    public required TradingPair Pair { get; init; }
    public required CandleInterval Interval { get; init; }

    public required MarketCandle ReferenceCandle { get; init; }

    public RsiReading? Rsi { get; init; }
    public MacdReading? Macd { get; init; }
    public IReadOnlyList<EmaReading> Emas { get; init; } = [];

    public VolumeReading? Volume { get; init; }
    public SupportResistanceReading? SupportResistance { get; init; }

    public IReadOnlyList<MarketTrendReading> Trends { get; init; } = [];
    public IReadOnlyList<PriceActionReading> PriceActions { get; init; } = [];

    public required DateTimeOffset EvaluatedAtUtc { get; init; }
}
