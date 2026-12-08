namespace CryptoMonitor.Analysis.Configuration;

public sealed record IndicatorConfiguration
{
    // RSI
    public int RsiPeriod { get; init; } = 14;

    // EMA
    public IReadOnlyList<int> EmaPeriods { get; init; } = [20, 50, 200];

    // MACD
    public int MacdFastPeriod { get; init; } = 12;
    public int MacdSlowPeriod { get; init; } = 26;
    public int MacdSignalPeriod { get; init; } = 9;

    // Volume
    public int VolumeAveragePeriod { get; init; } = 20;

    // Support/Resistance configuration
    public int SupportResistanceLookback { get; init; } = 100;
    public int PivotStrength { get; init; } = 3;
    public decimal LevelTolerancePercent { get; init; } = 0.5m;
    public int MinimumLevelTouches { get; init; } = 2;

    public int AtrPeriod { get; init; } = 14;
    public int AdxPeriod { get; init; } = 14;
    public int BollingerBandsPeriod { get; init; } = 20;
    public double BollingerBandsStandardDeviations { get; init; } = 2.0;
}
