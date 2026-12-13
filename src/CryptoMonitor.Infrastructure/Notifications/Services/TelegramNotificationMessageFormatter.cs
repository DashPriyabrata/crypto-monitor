using CryptoMonitor.Analysis.Notifications;
using CryptoMonitor.Analysis.Notifications.Interfaces;
using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Evidence;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace CryptoMonitor.Infrastructure.Notifications.Services;

public sealed class TelegramNotificationMessageFormatter : INotificationMessageFormatter
{
    private const string PriceFormat = "0.############################";
    private const string SupportResistancePriceFormat = "0.00";

    private readonly TimeZoneInfo _timeZone;

    public TelegramNotificationMessageFormatter(IOptions<NotificationMessageOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZoneId);
    }

    public string Format(MarketAlert alert)
    {
        ArgumentNullException.ThrowIfNull(alert);

        var localGeneratedAt = TimeZoneInfo.ConvertTime(alert.GeneratedAtUtc, _timeZone);

        var quoteAsset = alert.Pair.QuoteAsset;

        var message = new List<string>
        {
            $"<b>{FormatAlertType(alert.Type)}</b>",
            $"<b>{Encode(alert.Pair.BaseAsset)} / {Encode(alert.Pair.QuoteAsset)}</b>",
            $"<b>{FormatInterval(alert.Interval).ToUpperInvariant()} timeframe · {Encode(alert.Strength.ToString())} strength</b>",
            $"<b>Trigger Price: {FormatPrice(alert.TriggerPrice, quoteAsset)}</b>",
            $"Generated: {localGeneratedAt.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)} · {localGeneratedAt:HH:mm} (UTC{localGeneratedAt:zzz})"
        };

        if (alert.Setup is not null)
        {
            message.Add(string.Empty);
            message.Add("<b>Trade Setup</b>");
            message.Add($"<b>Entry:</b> {FormatPrice(alert.Setup.EntryPriceLow, quoteAsset)} - {FormatPrice(alert.Setup.EntryPriceHigh, quoteAsset)}");
            message.Add($"<b>Stop Loss:</b> {FormatPrice(alert.Setup.StopLossPrice, quoteAsset)}");

            for (var i = 0; i < alert.Setup.TargetPrices.Count; i++)
            {
                message.Add($"<b>Target {i + 1}:</b> {FormatPrice(alert.Setup.TargetPrices[i], quoteAsset)}");
            }

            if (alert.Setup.RiskRewardRatio.HasValue)
            {
                message.Add($"<b>R:R:</b> {alert.Setup.RiskRewardRatio.Value.ToString("0.##", CultureInfo.InvariantCulture)}");
            }
        }

        if (alert.Evidence.Count > 0)
        {
            message.Add(string.Empty);
            message.Add("<b>Evidence:</b>");

            var supportResistanceAdded = false;

            foreach (var evidence in alert.Evidence)
            {
                if (evidence.Type == EvidenceType.SupportResistance)
                {
                    if (!supportResistanceAdded)
                    {
                        message.Add(FormatSupportResistanceEvidence(alert.Evidence, quoteAsset));
                        supportResistanceAdded = true;
                    }

                    continue;
                }

                message.Add(FormatEvidence(evidence));
            }
        }

        return string.Join('\n', message);
    }

    private static string FormatAlertType(AlertType type)
    {
        return type switch
        {
            AlertType.BuyWarning => "🟡 BUY WARNING",
            AlertType.BuyConfirmed => "🟢 BUY CONFIRMED",
            AlertType.BuyReversal => "🔄 BUY REVERSAL",
            AlertType.SellWarning => "🟡 SELL WARNING",
            AlertType.SellConfirmed => "🔴 SELL CONFIRMED",
            AlertType.SellReversal => "🔄 SELL REVERSAL",
            _ => Encode(type.ToString())
        };
    }

    private static string FormatInterval(CandleInterval interval)
    {
        return interval switch
        {
            CandleInterval.FiveMinutes => "5m",
            CandleInterval.FifteenMinutes => "15m",
            CandleInterval.OneHour => "1h",
            CandleInterval.FourHours => "4h",
            CandleInterval.OneDay => "1d",
            _ => Encode(interval.ToString())
        };
    }

    private static string FormatPrice(decimal price, string quoteAsset)
    {
        return $"{price.ToString(PriceFormat, CultureInfo.InvariantCulture)} {Encode(quoteAsset)}";
    }

    private static string Encode(string value)
    {
        return WebUtility.HtmlEncode(value);
    }

    private static string FormatEvidence(SignalEvidence evidence)
    {
        var description = FormatEvidenceDescription(evidence);

        return $"• <b>{FormatEvidenceType(evidence.Type)}:</b> {Encode(description)} [{Encode(evidence.Assessment.ToString())}]";
    }

    private static string FormatEvidenceDescription(SignalEvidence evidence)
    {
        var description = evidence.Description;

        return evidence.Type switch
        {
            EvidenceType.MarketTrend => RemovePrefix(description, "Current market trend: "),

            EvidenceType.Adx when description.Contains("weak trend", StringComparison.OrdinalIgnoreCase) => "Trend strength is weak.",

            EvidenceType.Adx when description.Contains("sufficient trend strength", StringComparison.OrdinalIgnoreCase) =>
                "Trend strength is sufficient.",

            EvidenceType.Volume when description.Contains("not above its average", StringComparison.OrdinalIgnoreCase) => "Below average volume.",

            EvidenceType.Volume when description.Contains("above its average", StringComparison.OrdinalIgnoreCase) => "Above average volume.",

            EvidenceType.PriceAction => FormatPriceAction(description),

            EvidenceType.Macd => CapitalizeFirst(RemovePrefix(evidence.Description, "MACD ")),
            EvidenceType.Rsi => CapitalizeFirst(RemovePrefix(evidence.Description, "RSI ")),

            _ => description
        };
    }

    private static string FormatSupportResistanceEvidence(IReadOnlyList<SignalEvidence> evidence, string quoteAsset)
    {
        var support = evidence.FirstOrDefault(x =>
            x.Type == EvidenceType.SupportResistance &&
            x.Description.StartsWith("Nearest support level:", StringComparison.Ordinal));
        var resistance = evidence.FirstOrDefault(x =>
            x.Type == EvidenceType.SupportResistance &&
            x.Description.StartsWith("Nearest resistance level:", StringComparison.Ordinal));

        if (support is null && resistance is null)
        {
            var fallback = evidence.First(x => x.Type == EvidenceType.SupportResistance);
            return FormatEvidence(fallback);
        }

        var levels = new List<string>();
        if (support is not null)
        {
            levels.Add($"Support ({FormatEvidencePrice(support.ObservedValue, quoteAsset)})");
        }

        if (resistance is not null)
        {
            levels.Add($"Resistance ({FormatEvidencePrice(resistance.ObservedValue, quoteAsset)})");
        }

        var assessment = support?.Assessment ?? resistance!.Assessment;

        return $"• <b>{Encode(string.Join(" / ", levels))}.</b> [{Encode(assessment.ToString())}]";
    }

    private static string FormatEvidencePrice(decimal? price, string quoteAsset)
    {
        if (!price.HasValue)
        {
            return Encode(quoteAsset);
        }

        var formattedPrice = price.Value.ToString(SupportResistancePriceFormat, CultureInfo.InvariantCulture);

        return quoteAsset is "USD" or "USDT" or "USDC" or "BUSD"
            ? $"${formattedPrice}"
            : $"{formattedPrice} {Encode(quoteAsset)}";
    }

    private static string RemovePrefix(string value, string prefix)
    {
        return value.StartsWith(prefix, StringComparison.Ordinal) ? value[prefix.Length..] : value;
    }

    private static string FormatEvidenceType(EvidenceType type)
    {
        return type switch
        {
            EvidenceType.Macd => "MACD",
            EvidenceType.Rsi => "RSI",
            EvidenceType.Adx => "ADX",
            EvidenceType.MovingAverage => "Moving Average",
            EvidenceType.MarketTrend => "Market Trend",
            EvidenceType.Volume => "Volume",
            EvidenceType.PriceAction => "Price Action",
            EvidenceType.SupportResistance => "Support / Resistance",
            _ => Encode(type.ToString())
        };
    }

    private static string FormatPriceAction(string description)
    {
        var pattern = RemovePrefix(description, "Latest detected price action: ");

        return Regex.Replace(pattern, "([a-z0-9])([A-Z])", "$1 $2");
    }

    private static string CapitalizeFirst(string value)
    {
        return string.IsNullOrEmpty(value) ? value : char.ToUpperInvariant(value[0]) + value[1..];
    }
}
