using CryptoMonitor.Analysis.MarketData.Interfaces;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;
using CryptoMonitor.Infrastructure;
using CryptoMonitor.Infrastructure.MarketData.Binance;
using CryptoMonitor.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using System.Net;

namespace CryptoMonitor.Tests.Infrastructure;

public class DependencyInjectionTests
{
    readonly IDictionary<string, string?> configurationValues = new Dictionary<string, string?>
    {
        ["ConnectionStrings:Storage"] = "UseDevelopmentStorage=true",

        [$"StorageOptions:Tables:{StorageTableNames.AlertTrackingStates}"] = "AlertTrackingStates",
        [$"StorageOptions:Tables:{StorageTableNames.PairNotificationStates}"] = "PairNotificationStates",
        [$"StorageOptions:Tables:{StorageTableNames.DailyNotificationBudgets}"] = "DailyNotificationBudgets",
        [$"StorageOptions:Tables:{StorageTableNames.NotificationDeliveryClaims}"] = "NotificationDeliveryClaims",
        [$"StorageOptions:Tables:{StorageTableNames.PairNotificationClaims}"] = "PairNotificationClaims",
        [$"StorageOptions:Tables:{StorageTableNames.MarketCandles}"] = "MarketCandles"
    };

    [Fact]
    public void AddInfrastructure_RegistersBinanceMarketDataSource()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configurationValues)
            .Build();

        var services = new ServiceCollection();

        services.AddInfrastructure(configuration);

        using var serviceProvider = services.BuildServiceProvider();

        var marketDataSource = serviceProvider.GetRequiredService<IMarketDataSource>();

        Assert.NotNull(marketDataSource);
        Assert.IsType<BinanceMarketDataSource>(marketDataSource);
    }

    [Fact]
    public async Task AddInfrastructure_ConfiguresBinanceHttpClientBaseAddress()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(configurationValues).Build();
        var handler = new StubHttpMessageHandler();
        var services = new ServiceCollection();

        services.AddInfrastructure(configuration);

        services.Configure<HttpClientFactoryOptions>(
            typeof(IMarketDataSource).Name,
            options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = handler));

        using var serviceProvider = services.BuildServiceProvider();
        var marketDataSource = serviceProvider.GetRequiredService<IMarketDataSource>();
        var pair = new TradingPair { BaseAsset = "DASH", QuoteAsset = "USDT" };

        await marketDataSource.GetCandlesAsync(pair, CandleInterval.FourHours, 100);

        Assert.NotNull(handler.RequestUri);
        Assert.Equal("https", handler.RequestUri.Scheme);
        Assert.Equal("data-api.binance.vision", handler.RequestUri.Host);
        Assert.Equal("/api/v3/klines", handler.RequestUri.AbsolutePath);
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("[]")
            });
        }
    }
}