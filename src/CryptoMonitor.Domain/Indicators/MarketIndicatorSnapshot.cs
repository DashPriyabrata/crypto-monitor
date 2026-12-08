using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Domain.Indicators;

public sealed record MarketIndicatorSnapshot
{
    public required TradingPair Pair { get; init; }

    public required CandleInterval Interval { get; init; }

    public required DateTimeOffset CandleCloseTimeUtc { get; init; }

    public IReadOnlyList<EmaReading> Emas { get; init; } = [];

    public RsiReading? Rsi { get; init; }

    public MacdReading? Macd { get; init; }

    public VolumeReading? Volume { get; init; }

    public AtrReading? Atr { get; init; }

    public AdxReading? Adx { get; init; }

    public ObvReading? Obv { get; init; }

    public BollingerBandsReading? BollingerBands { get; init; }

    public SupportResistanceReading? SupportResistance { get; init; }

    public IReadOnlyList<PriceActionReading> PriceActions { get; init; } = [];

    public MarketTrendReading? MarketTrend { get; init; }

    public required decimal ClosePrice { get; init; }
}