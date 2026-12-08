using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Interfaces;
using CryptoMonitor.Analysis.MarketData;
using CryptoMonitor.Analysis.MarketTrend.Interfaces;
using CryptoMonitor.Analysis.PriceAction.Interfaces;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.MarketData;

namespace CryptoMonitor.Analysis.Indicators.Services;

public sealed class MarketIndicatorCalculator : IMarketIndicatorCalculator
{
    private readonly IExponentialMovingAverageCalculator _emaCalculator;
    private readonly IRelativeStrengthIndexCalculator _rsiCalculator;
    private readonly IMacdCalculator _macdCalculator;
    private readonly IVolumeCalculator _volumeCalculator;
    private readonly IAverageTrueRangeCalculator _atrCalculator;
    private readonly IAdxCalculator _adxCalculator;
    private readonly IObvCalculator _obvCalculator;
    private readonly IBollingerBandsCalculator _bollingerBandsCalculator;
    private readonly ISupportResistanceCalculator _supportResistanceCalculator;
    private readonly IPriceActionCalculator _priceActionCalculator;
    private readonly IMarketTrendCalculator _marketTrendCalculator;
    private readonly IndicatorConfiguration _configuration;

    public MarketIndicatorCalculator(
        IExponentialMovingAverageCalculator emaCalculator,
        IRelativeStrengthIndexCalculator rsiCalculator,
        IMacdCalculator macdCalculator,
        IVolumeCalculator volumeCalculator,
        IAverageTrueRangeCalculator atrCalculator,
        IAdxCalculator adxCalculator,
        IObvCalculator obvCalculator,
        IBollingerBandsCalculator bollingerBandsCalculator,
        ISupportResistanceCalculator supportResistanceCalculator,
        IPriceActionCalculator priceActionCalculator,
        IMarketTrendCalculator marketTrendCalculator,
        IndicatorConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(emaCalculator);
        ArgumentNullException.ThrowIfNull(rsiCalculator);
        ArgumentNullException.ThrowIfNull(macdCalculator);
        ArgumentNullException.ThrowIfNull(volumeCalculator);
        ArgumentNullException.ThrowIfNull(atrCalculator);
        ArgumentNullException.ThrowIfNull(adxCalculator);
        ArgumentNullException.ThrowIfNull(obvCalculator);
        ArgumentNullException.ThrowIfNull(bollingerBandsCalculator);
        ArgumentNullException.ThrowIfNull(supportResistanceCalculator);
        ArgumentNullException.ThrowIfNull(priceActionCalculator);
        ArgumentNullException.ThrowIfNull(marketTrendCalculator);
        ArgumentNullException.ThrowIfNull(configuration);

        _emaCalculator = emaCalculator;
        _rsiCalculator = rsiCalculator;
        _macdCalculator = macdCalculator;
        _volumeCalculator = volumeCalculator;
        _atrCalculator = atrCalculator;
        _adxCalculator = adxCalculator;
        _obvCalculator = obvCalculator;
        _bollingerBandsCalculator = bollingerBandsCalculator;
        _supportResistanceCalculator = supportResistanceCalculator;
        _priceActionCalculator = priceActionCalculator;
        _marketTrendCalculator = marketTrendCalculator;
        _configuration = configuration;
    }

    public MarketIndicatorSnapshot Calculate(IReadOnlyList<MarketCandle> candles)
    {
        ArgumentNullException.ThrowIfNull(candles);

        if (!CandleDataValidator.AreValid(candles))
        {
            throw new ArgumentException("Candle data contains invalid candles.", nameof(candles));
        }

        var emas = _configuration.EmaPeriods
            .Select(period => _emaCalculator.Calculate(candles, period))
            .Where(reading => reading is not null)
            .Select(reading => reading!)
            .ToList();

        var snapshot = new MarketIndicatorSnapshot
        {
            Pair = candles[^1].Pair,
            Interval = candles[^1].Interval,
            CandleCloseTimeUtc = candles[^1].CloseTimeUtc,
            ClosePrice = candles[^1].Close,
            Emas = emas,
            Rsi = _rsiCalculator.Calculate(candles),
            Macd = _macdCalculator.Calculate(candles),
            Volume = _volumeCalculator.Calculate(candles),
            Atr = _atrCalculator.Calculate(candles),
            Adx = _adxCalculator.Calculate(candles),
            Obv = _obvCalculator.Calculate(candles),
            BollingerBands = _bollingerBandsCalculator.Calculate(candles),
            SupportResistance = _supportResistanceCalculator.Calculate(candles),
            PriceActions = _priceActionCalculator.Calculate(candles),
        };

        return snapshot with
        {
            MarketTrend = _marketTrendCalculator.Calculate(snapshot)
        };
    }
}