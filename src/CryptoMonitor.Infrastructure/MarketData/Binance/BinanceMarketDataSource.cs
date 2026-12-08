using CryptoMonitor.Analysis.MarketData.Interfaces;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.MarketData;
using CryptoMonitor.Domain.Trading;
using System.Globalization;
using System.Text.Json;

namespace CryptoMonitor.Infrastructure.MarketData.Binance;

public sealed class BinanceMarketDataSource(HttpClient httpClient) : IMarketDataSource
{
    private const int MaximumLimit = 1000;
    private const string KlinesEndpoint = "/api/v3/klines";

    public async Task<IReadOnlyList<MarketCandle>> GetCandlesAsync(TradingPair pair, CandleInterval interval, int limit,
        DateTimeOffset? startTimeUtc = null, DateTimeOffset? endTimeUtc = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pair);

        if (string.IsNullOrWhiteSpace(pair.BaseAsset) || string.IsNullOrWhiteSpace(pair.QuoteAsset))
        {
            throw new ArgumentException("Trading pair assets are required.", nameof(pair));
        }

        if (limit is < 1 or > MaximumLimit)
        {
            throw new ArgumentOutOfRangeException(nameof(limit), $"Limit must be between 1 and {MaximumLimit}.");
        }

        if (startTimeUtc.HasValue && endTimeUtc.HasValue && startTimeUtc.Value > endTimeUtc.Value)
        {
            throw new ArgumentException("Start time cannot be later than end time.");
        }

        var queryParameters = new List<string>
        {
            $"symbol={Uri.EscapeDataString(pair.Symbol)}",
            $"interval={GetBinanceInterval(interval)}",
            $"limit={limit}"
        };

        if (startTimeUtc.HasValue)
        {
            queryParameters.Add($"startTime={startTimeUtc.Value.ToUnixTimeMilliseconds()}");
        }

        if (endTimeUtc.HasValue)
        {
            queryParameters.Add($"endTime={endTimeUtc.Value.ToUnixTimeMilliseconds()}");
        }

        var requestUri = $"{KlinesEndpoint}?{string.Join("&", queryParameters)}";

        using var response = await httpClient.GetAsync(requestUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);

        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("Binance returned an invalid kline response.");
        }

        var candles = new List<MarketCandle>();

        foreach (var kline in document.RootElement.EnumerateArray())
        {
            candles.Add(ParseKline(kline, pair, interval));
        }

        return candles;
    }

    private static MarketCandle ParseKline(JsonElement kline, TradingPair pair, CandleInterval interval)
    {
        if (kline.ValueKind != JsonValueKind.Array || kline.GetArrayLength() < 11)
        {
            throw new JsonException("Binance returned an incomplete kline.");
        }

        return new MarketCandle
        {
            Pair = pair,
            Interval = interval,

            OpenTimeUtc = DateTimeOffset.FromUnixTimeMilliseconds(kline[0].GetInt64()),

            Open = ParseDecimal(kline[1]),
            High = ParseDecimal(kline[2]),
            Low = ParseDecimal(kline[3]),
            Close = ParseDecimal(kline[4]),
            Volume = ParseDecimal(kline[5]),

            CloseTimeUtc = DateTimeOffset.FromUnixTimeMilliseconds(kline[6].GetInt64()),

            QuoteAssetVolume = ParseDecimal(kline[7]),
            NumberOfTrades = kline[8].GetInt64(),
            TakerBuyBaseVolume = ParseDecimal(kline[9]),
            TakerBuyQuoteVolume = ParseDecimal(kline[10])
        };
    }

    private static decimal ParseDecimal(JsonElement element)
    {
        var value = element.GetString();

        return decimal.Parse(value!, NumberStyles.Number, CultureInfo.InvariantCulture);
    }

    private static string GetBinanceInterval(CandleInterval interval) =>
        interval switch
        {
            CandleInterval.FiveMinutes => "5m",
            CandleInterval.FifteenMinutes => "15m",
            CandleInterval.OneHour => "1h",
            CandleInterval.FourHours => "4h",
            CandleInterval.OneDay => "1d",
            _ => throw new ArgumentOutOfRangeException(nameof(interval), interval, "Unsupported candle interval.")
        };
}
