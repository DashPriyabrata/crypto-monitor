using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;
using CryptoMonitor.Infrastructure.MarketData.Binance;
using System.Net;
using System.Text;

namespace CryptoMonitor.Tests.Infrastructure;

public sealed class BinanceMarketDataSourceTests
{
    private const string BaseUrl = "https://data-api.binance.vision";

    private static readonly TradingPair Pair = new()
    {
        BaseAsset = "DASH",
        QuoteAsset = "USDT"
    };

    private static readonly DateTimeOffset OpenTime = DateTimeOffset.FromUnixTimeMilliseconds(1796198400000);

    [Fact]
    public async Task GetCandlesAsync_UsesCorrectEndpointAndQueryParameters()
    {
        var handler = new StubHttpMessageHandler(_ => CreateResponse(HttpStatusCode.OK, "[]"));

        using var httpClient = CreateHttpClient(handler);
        var source = new BinanceMarketDataSource(httpClient);

        var startTime = OpenTime;
        var endTime = OpenTime.AddDays(7);

        await source.GetCandlesAsync(
            Pair,
            CandleInterval.FourHours,
            1000,
            startTime,
            endTime);

        var request = Assert.IsType<Uri>(handler.RequestUri);

        Assert.Equal("/api/v3/klines", request.AbsolutePath);
        Assert.Contains("symbol=DASHUSDT", request.Query);
        Assert.Contains("interval=4h", request.Query);
        Assert.Contains("limit=1000", request.Query);
        Assert.Contains($"startTime={startTime.ToUnixTimeMilliseconds()}", request.Query);
        Assert.Contains($"endTime={endTime.ToUnixTimeMilliseconds()}", request.Query);
    }

    [Fact]
    public async Task GetCandlesAsync_MapsAllKlineFieldsCorrectly()
    {
        var handler = new StubHttpMessageHandler(_ => CreateResponse(HttpStatusCode.OK, CreateSingleKlineResponse()));

        using var httpClient = CreateHttpClient(handler);
        var source = new BinanceMarketDataSource(httpClient);

        var result = await source.GetCandlesAsync(Pair, CandleInterval.FourHours, 100);

        var candle = Assert.Single(result);

        Assert.Equal(Pair, candle.Pair);
        Assert.Equal(CandleInterval.FourHours, candle.Interval);
        Assert.Equal(OpenTime, candle.OpenTimeUtc);

        Assert.Equal(125.12345678m, candle.Open);
        Assert.Equal(128.98765432m, candle.High);
        Assert.Equal(124.00000001m, candle.Low);
        Assert.Equal(127.50000000m, candle.Close);
        Assert.Equal(12345.67890123m, candle.Volume);

        Assert.Equal(OpenTime.AddHours(4).AddMilliseconds(-1), candle.CloseTimeUtc);

        Assert.Equal(1567890.12345678m, candle.QuoteAssetVolume);
        Assert.Equal(123456L, candle.NumberOfTrades);
        Assert.Equal(6789.12345678m, candle.TakerBuyBaseVolume);
        Assert.Equal(862345.67890123m, candle.TakerBuyQuoteVolume);
    }

    [Fact]
    public async Task GetCandlesAsync_ReturnsMultipleCandlesInResponseOrder()
    {
        var secondOpenTime = OpenTime.AddHours(4);

        var response = $$"""
        [
            {{CreateKline(OpenTime)}},
            {{CreateKline(secondOpenTime)}}
        ]
        """;

        var handler = new StubHttpMessageHandler(_ => CreateResponse(HttpStatusCode.OK, response));

        using var httpClient = CreateHttpClient(handler);
        var source = new BinanceMarketDataSource(httpClient);

        var result = await source.GetCandlesAsync(Pair, CandleInterval.FourHours, 100);

        Assert.Equal(2, result.Count);
        Assert.Equal(OpenTime, result[0].OpenTimeUtc);
        Assert.Equal(secondOpenTime, result[1].OpenTimeUtc);
    }

    [Fact]
    public async Task GetCandlesAsync_EmptyResponse_ReturnsEmptyCollection()
    {
        var handler = new StubHttpMessageHandler(_ => CreateResponse(HttpStatusCode.OK, "[]"));

        using var httpClient = CreateHttpClient(handler);
        var source = new BinanceMarketDataSource(httpClient);

        var result = await source.GetCandlesAsync(Pair, CandleInterval.FourHours, 100);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetCandlesAsync_InvalidLimit_ThrowsArgumentOutOfRangeException()
    {
        var handler = new StubHttpMessageHandler(_ => CreateResponse(HttpStatusCode.OK, "[]"));

        using var httpClient = CreateHttpClient(handler);
        var source = new BinanceMarketDataSource(httpClient);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => source.GetCandlesAsync(Pair, CandleInterval.FourHours, 1001));

        Assert.Null(handler.RequestUri);
    }

    [Fact]
    public async Task GetCandlesAsync_StartTimeAfterEndTime_ThrowsArgumentException()
    {
        var handler = new StubHttpMessageHandler(_ => CreateResponse(HttpStatusCode.OK, "[]"));

        using var httpClient = CreateHttpClient(handler);
        var source = new BinanceMarketDataSource(httpClient);

        await Assert.ThrowsAsync<ArgumentException>(
            () => source.GetCandlesAsync(
                Pair,
                CandleInterval.FourHours,
                100,
                OpenTime.AddDays(2),
                OpenTime));

        Assert.Null(handler.RequestUri);
    }

    [Fact]
    public async Task GetCandlesAsync_InvalidJson_ThrowsJsonException()
    {
        var handler = new StubHttpMessageHandler(_ => CreateResponse(HttpStatusCode.OK, "not-json"));

        using var httpClient = CreateHttpClient(handler);
        var source = new BinanceMarketDataSource(httpClient);

        await Assert.ThrowsAnyAsync<System.Text.Json.JsonException>(() => source.GetCandlesAsync(Pair, CandleInterval.FourHours, 100));
    }

    [Fact]
    public async Task GetCandlesAsync_IncompleteKline_ThrowsJsonException()
    {
        var handler = new StubHttpMessageHandler(_ => CreateResponse(HttpStatusCode.OK, "[[1796198400000,\"125\"]]"));

        using var httpClient = CreateHttpClient(handler);
        var source = new BinanceMarketDataSource(httpClient);

        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => source.GetCandlesAsync(Pair, CandleInterval.FourHours, 100));
    }

    [Fact]
    public async Task GetCandlesAsync_HttpError_ThrowsHttpRequestException()
    {
        var handler = new StubHttpMessageHandler(_ => CreateResponse(HttpStatusCode.TooManyRequests, """{"code":-1003,"msg":"Too many requests"}"""));

        using var httpClient = CreateHttpClient(handler);
        var source = new BinanceMarketDataSource(httpClient);

        await Assert.ThrowsAsync<HttpRequestException>(() => source.GetCandlesAsync(Pair, CandleInterval.FourHours, 100));
    }

    [Fact]
    public async Task GetCandlesAsync_CancelledRequest_PropagatesCancellation()
    {
        var handler = new StubHttpMessageHandler((_, _) => Task.FromCanceled<HttpResponseMessage>(new CancellationToken(true)));

        using var httpClient = CreateHttpClient(handler);
        var source = new BinanceMarketDataSource(httpClient);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => source.GetCandlesAsync(Pair, CandleInterval.FourHours, 100));
    }

    private static HttpClient CreateHttpClient(StubHttpMessageHandler handler)
    {
        return new HttpClient(handler)
        {
            BaseAddress = new Uri(BaseUrl)
        };
    }

    private static HttpResponseMessage CreateResponse(HttpStatusCode statusCode, string content)
    {
        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(content, Encoding.UTF8, "application/json")
        };
    }

    private static string CreateSingleKlineResponse()
    {
        return $$"""
        [
            {{CreateKline(OpenTime)}}
        ]
        """;
    }

    private static string CreateKline(DateTimeOffset openTime)
    {
        var openTimeMs = openTime.ToUnixTimeMilliseconds();
        var closeTimeMs = openTime.AddHours(4).AddMilliseconds(-1)
            .ToUnixTimeMilliseconds();

        return $$"""
        [
            {{openTimeMs}},
            "125.12345678",
            "128.98765432",
            "124.00000001",
            "127.50000000",
            "12345.67890123",
            {{closeTimeMs}},
            "1567890.12345678",
            123456,
            "6789.12345678",
            "862345.67890123",
            "0"
        ]
        """;
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responseFactory)
        : HttpMessageHandler
    {
        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
            : this((request, _) => Task.FromResult(responseFactory(request)))
        {
        }

        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;

            return responseFactory(request, cancellationToken);
        }
    }
}
