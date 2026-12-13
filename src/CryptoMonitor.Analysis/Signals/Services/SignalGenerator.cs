
using CryptoMonitor.Analysis.Signals.Interfaces;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Evidence;
using CryptoMonitor.Domain.Indicators;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Analysis.Signals.Services;

public sealed class SignalGenerator : ISignalGenerator
{
    private const decimal MinimumAdx = 20m;
    private const decimal StrongAdx = 25m;

    private const decimal MinimumBuyRsi = 50m;
    private const decimal MaximumBuyRsi = 70m;

    private const decimal MinimumSellRsi = 30m;
    private const decimal MaximumSellRsi = 50m;

    public TradeSignal? Generate(MarketIndicatorSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var ema20 = snapshot.Emas.FirstOrDefault(x => x.Period == 20);
        var ema50 = snapshot.Emas.FirstOrDefault(x => x.Period == 50);
        var ema200 = snapshot.Emas.FirstOrDefault(x => x.Period == 200);

        var rsi = snapshot.Rsi?.Value;
        var macd = snapshot.Macd;
        var adx = snapshot.Adx?.Adx;

        // Minimum data required to evaluate directional evidence.
        if (ema20 is null || ema50 is null || rsi is null || macd is null)
        {
            return null;
        }

        var buyVotes = 0;
        var sellVotes = 0;

        // EMA directional evidence.
        if (ema20.Value > ema50.Value)
            buyVotes++;
        else if (ema20.Value < ema50.Value)
            sellVotes++;

        // MACD directional evidence.
        if (macd.MacdLine > macd.SignalLine && macd.Histogram > 0)
        {
            buyVotes++;
        }
        else if (macd.MacdLine < macd.SignalLine && macd.Histogram < 0)
        {
            sellVotes++;
        }

        // RSI directional evidence.
        if (rsi >= MinimumBuyRsi && rsi < MaximumBuyRsi)
            buyVotes++;

        if (rsi > MinimumSellRsi && rsi <= MaximumSellRsi)
            sellVotes++;

        // Require at least two agreeing indicators.
        // Conflicting directional evidence prevents a signal.
        if (buyVotes < 2 && sellVotes < 2)
            return null;

        if (buyVotes >= 2 && sellVotes >= 2)
            return null;

        var direction = buyVotes >= 2 ? SignalDirection.Buy : SignalDirection.Sell;

        var isBuy = direction == SignalDirection.Buy;

        // Full confirmation requires all three directional
        // indicators to agree, complete EMA alignment,
        // matching market trend and sufficient ADX.
        var allDirectionalIndicatorsAgree = isBuy ? buyVotes == 3 : sellVotes == 3;

        var trendDirection = snapshot.MarketTrend?.Direction;

        var isCounterTrend = (trendDirection == TrendDirection.Bullish && !isBuy) || (trendDirection == TrendDirection.Bearish && isBuy);

        if (isCounterTrend && !allDirectionalIndicatorsAgree)
        {
            return null;
        }

        var emaAlignmentConfirmed =
            ema200 is not null &&
            (isBuy
                ? ema20.Value > ema50.Value &&
                  ema50.Value > ema200.Value
                : ema20.Value < ema50.Value &&
                  ema50.Value < ema200.Value);

        var trendConfirmed = trendDirection == (isBuy ? TrendDirection.Bullish : TrendDirection.Bearish);

        var adxConfirmed = adx.HasValue && adx.Value >= MinimumAdx;

        var isConfirmed =
            allDirectionalIndicatorsAgree &&
            emaAlignmentConfirmed &&
            trendConfirmed &&
            adxConfirmed;

        var strength = !isConfirmed
            ? SignalStrength.Weak
            : adx!.Value >= StrongAdx
                ? SignalStrength.Strong
                : SignalStrength.Moderate;

        return new TradeSignal
        {
            Pair = snapshot.Pair,
            Interval = snapshot.Interval,
            Direction = direction,
            Strength = strength,
            GeneratedAtUtc = snapshot.CandleCloseTimeUtc,
            TriggerPrice = snapshot.ClosePrice,
            Evidence = BuildEvidence(snapshot, direction)
        };
    }

    private static List<SignalEvidence> BuildEvidence(MarketIndicatorSnapshot snapshot, SignalDirection direction)
    {
        var isBuy = direction == SignalDirection.Buy;
        var timestamp = snapshot.CandleCloseTimeUtc;

        var evidence = new List<SignalEvidence>();

        var ema20 = snapshot.Emas.First(x => x.Period == 20);
        var ema50 = snapshot.Emas.First(x => x.Period == 50);
        var ema200 = snapshot.Emas.FirstOrDefault(x => x.Period == 200);

        // Moving average evidence.
        var emaSupports = isBuy ? ema20.Value > ema50.Value : ema20.Value < ema50.Value;

        evidence.Add(new SignalEvidence
        {
            Type = EvidenceType.MovingAverage,
            Assessment = emaSupports
                ? EvidenceAssessment.Supports
                : EvidenceAssessment.Opposes,
            Description = ema200 is null
                ? emaSupports
                    ? "EMA 20 and EMA 50 support the signal direction."
                    : "EMA 20 and EMA 50 do not support the signal direction."
                : emaSupports
                    ? isBuy
                        ? "EMA 20 and EMA 50 confirm bullish alignment."
                        : "EMA 20 and EMA 50 confirm bearish alignment."
                    : isBuy
                        ? "EMA 20 and EMA 50 do not confirm bullish alignment."
                        : "EMA 20 and EMA 50 do not confirm bearish alignment.",
            ObservedValue = ema20.Value,
            ObservedAtUtc = timestamp
        });

        // Market trend evidence.
        var trendDirection = snapshot.MarketTrend?.Direction;

        var trendSupports = isBuy ? trendDirection == TrendDirection.Bullish : trendDirection == TrendDirection.Bearish;

        evidence.Add(new SignalEvidence
        {
            Type = EvidenceType.MarketTrend,
            Assessment = trendSupports ? EvidenceAssessment.Supports : trendDirection is null or TrendDirection.Unknown
                ? EvidenceAssessment.Neutral : EvidenceAssessment.Opposes,
            Description = $"Current market trend: {trendDirection?.ToString() ?? "Unavailable"}.",
            ObservedAtUtc = timestamp
        });

        // MACD evidence.
        var macd = snapshot.Macd!;

        var macdSupports = isBuy
            ? macd.MacdLine > macd.SignalLine && macd.Histogram > 0
            : macd.MacdLine < macd.SignalLine && macd.Histogram < 0;

        evidence.Add(new SignalEvidence
        {
            Type = EvidenceType.Macd,
            Assessment = macdSupports ? EvidenceAssessment.Supports : EvidenceAssessment.Opposes,
            Description = macdSupports
                ? isBuy ? "MACD confirms bullish momentum." : "MACD confirms bearish momentum."
                : isBuy ? "MACD does not confirm bullish momentum." : "MACD does not confirm bearish momentum.",
            ObservedValue = macd.Histogram,
            ObservedAtUtc = timestamp
        });

        // RSI evidence.
        var rsi = snapshot.Rsi!.Value;

        var rsiSupports = isBuy ? rsi >= MinimumBuyRsi && rsi < MaximumBuyRsi : rsi > MinimumSellRsi && rsi <= MaximumSellRsi;

        evidence.Add(new SignalEvidence
        {
            Type = EvidenceType.Rsi,
            Assessment = rsiSupports ? EvidenceAssessment.Supports : EvidenceAssessment.Opposes,
            Description = rsiSupports
                ? isBuy ? "RSI supports bullish momentum." : "RSI supports bearish momentum."
                : isBuy ? "RSI does not support bullish momentum." : "RSI does not support bearish momentum.",
            ObservedValue = rsi,
            ObservedAtUtc = timestamp
        });

        // ADX evidence.
        if (snapshot.Adx?.Adx is decimal adx)
        {
            evidence.Add(new SignalEvidence
            {
                Type = EvidenceType.Adx,
                Assessment = adx >= MinimumAdx ? EvidenceAssessment.Supports : EvidenceAssessment.Neutral,
                Description = adx >= MinimumAdx ? "ADX indicates sufficient trend strength." : "ADX indicates a weak trend.",
                ObservedValue = adx,
                ObservedAtUtc = timestamp
            });
        }

        // Volume evidence.
        if (snapshot.Volume is not null)
        {
            var volumeSupports = snapshot.Volume.CurrentVolume > snapshot.Volume.AverageVolume;

            evidence.Add(new SignalEvidence
            {
                Type = EvidenceType.Volume,
                Assessment = volumeSupports ? EvidenceAssessment.Supports : EvidenceAssessment.Neutral,
                Description = volumeSupports ? "Current volume is above its average." : "Current volume is not above its average.",
                ObservedValue = snapshot.Volume.CurrentVolume,
                ObservedAtUtc = timestamp
            });
        }

        // Support and resistance evidence.
        if (snapshot.SupportResistance is not null)
        {
            var nearestSupport = snapshot.SupportResistance.SupportLevels
                .Where(x => x.Price < snapshot.ClosePrice)
                .OrderByDescending(x => x.Price)
                .FirstOrDefault();

            var nearestResistance = snapshot.SupportResistance.ResistanceLevels
                .Where(x => x.Price > snapshot.ClosePrice)
                .OrderBy(x => x.Price)
                .FirstOrDefault();

            if (nearestSupport is not null)
            {
                evidence.Add(new SignalEvidence
                {
                    Type = EvidenceType.SupportResistance,
                    Assessment = EvidenceAssessment.Neutral,
                    Description = $"Nearest support level: {nearestSupport.Price}.",
                    ObservedValue = nearestSupport.Price,
                    ObservedAtUtc = timestamp
                });
            }

            if (nearestResistance is not null)
            {
                evidence.Add(new SignalEvidence
                {
                    Type = EvidenceType.SupportResistance,
                    Assessment = EvidenceAssessment.Neutral,
                    Description = $"Nearest resistance level: {nearestResistance.Price}.",
                    ObservedValue = nearestResistance.Price,
                    ObservedAtUtc = timestamp
                });
            }
        }

        // Price action evidence.
        var latestPriceAction = snapshot.PriceActions.OrderByDescending(x => x.DetectedAtUtc).FirstOrDefault();

        if (latestPriceAction is not null)
        {
            var supports = IsSupportingPriceAction(latestPriceAction.Pattern, direction);

            var opposes = IsOpposingPriceAction(latestPriceAction.Pattern, direction);

            evidence.Add(new SignalEvidence
            {
                Type = EvidenceType.PriceAction,
                Assessment = supports ? EvidenceAssessment.Supports : opposes ? EvidenceAssessment.Opposes : EvidenceAssessment.Neutral,
                Description = $"Latest detected price action: {latestPriceAction.Pattern}.",
                ObservedAtUtc = latestPriceAction.DetectedAtUtc
            });
        }

        return evidence;
    }

    private static bool IsSupportingPriceAction(PriceActionPattern pattern, SignalDirection direction)
    {
        return direction == SignalDirection.Buy
            ? pattern is PriceActionPattern.BullishEngulfing
                or PriceActionPattern.Hammer
            : pattern is PriceActionPattern.BearishEngulfing
                or PriceActionPattern.ShootingStar;
    }

    private static bool IsOpposingPriceAction(PriceActionPattern pattern, SignalDirection direction)
    {
        return direction == SignalDirection.Buy
            ? pattern is PriceActionPattern.BearishEngulfing
                or PriceActionPattern.ShootingStar
            : pattern is PriceActionPattern.BullishEngulfing
                or PriceActionPattern.Hammer;
    }
}
