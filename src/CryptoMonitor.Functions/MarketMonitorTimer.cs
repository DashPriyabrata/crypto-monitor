using CryptoMonitor.Analysis.Alerts.Interfaces;
using CryptoMonitor.Analysis.Indicators.Interfaces;
using CryptoMonitor.Analysis.MarketData.Interfaces;
using CryptoMonitor.Analysis.Notifications.Interfaces;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;
using CryptoMonitor.Functions.Configuration;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Options;

namespace CryptoMonitor.Functions;

public class MarketMonitorTimer
{
    private readonly ILogger _logger;
    private readonly IMarketDataSource _marketDataSource;
    private readonly IMarketCandleRepository _marketCandleRepository;
    private readonly IMarketIndicatorCalculator _marketIndicatorCalculator;
    private readonly IAlertProcessingService _alertProcessingService;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly MarketMonitorOptions _options;

    public MarketMonitorTimer(ILoggerFactory loggerFactory, IMarketDataSource marketDataSource, IMarketCandleRepository marketCandleRepository,
        IMarketIndicatorCalculator marketIndicatorCalculator, IAlertProcessingService alertProcessingService, IServiceScopeFactory scopeFactory,
        IOptions<MarketMonitorOptions> options)
    {
        _logger = loggerFactory.CreateLogger<MarketMonitorTimer>();
        _marketDataSource = marketDataSource;
        _marketCandleRepository = marketCandleRepository;
        _marketIndicatorCalculator = marketIndicatorCalculator;
        _alertProcessingService = alertProcessingService;
        _scopeFactory = scopeFactory;
        _options = options.Value;
    }

    [Function("MarketMonitorTimer")]
    public async Task Run([TimerTrigger("0 */5 * * * *")] TimerInfo myTimer, CancellationToken cancellationToken)
    {
        _logger.LogInformation("C# Timer trigger function executed at: {executionTime}", DateTime.UtcNow);

        if (myTimer.ScheduleStatus is not null)
        {
            _logger.LogInformation("Next timer schedule at: {nextSchedule}", myTimer.ScheduleStatus.Next);
        }

        foreach (var baseAsset in _options.ParsedBaseAssets)
        {
            try
            {
                await ProcessPairAsync(baseAsset, "USDT", cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to process market data for {BaseAsset}USDT. Continuing with the next pair.",
                    baseAsset);
            }
        }
    }

    private async Task ProcessPairAsync(string baseAsset, string quoteAsset, CancellationToken cancellationToken)
    {
        var symbol = $"{baseAsset}{quoteAsset}";
        const int candleLimit = 1000;
        const CandleInterval interval = CandleInterval.FourHours;
        var pair = new TradingPair
        {
            BaseAsset = baseAsset,
            QuoteAsset = quoteAsset
        };

        _logger.LogInformation("Fetching market candles for {Pair}", symbol);

        var latestOpenTime = await _marketCandleRepository.GetLatestOpenTimeAsync(pair, interval, cancellationToken);

        var candles = await _marketDataSource.GetCandlesAsync(pair, interval, candleLimit, startTimeUtc: latestOpenTime,
            cancellationToken: cancellationToken);

        foreach (var candle in candles)
        {
            await _marketCandleRepository.UpsertAsync(candle, cancellationToken);
        }

        _logger.LogInformation("Persisted {CandleCount} candles for {Pair}. Latest stored open time: {LatestOpenTime}",
            candles.Count,
            symbol,
            candles.Count > 0 ? candles[^1].OpenTimeUtc : latestOpenTime);

        var latestCandles = await _marketCandleRepository.GetLatestAsync(pair, interval, candleLimit, cancellationToken);

        if (latestCandles.Count == 0)
        {
            _logger.LogWarning("No historical candles available for {Pair}. Skipping analysis.", symbol);
            return;
        }

        var snapshot = _marketIndicatorCalculator.Calculate(latestCandles);

        var evaluatedAtUtc = DateTimeOffset.UtcNow;
        var result = await _alertProcessingService.ProcessAsync(snapshot, evaluatedAtUtc, cancellationToken);

        if (result.Alert is null)
        {
            _logger.LogInformation("No alert generated for {Pair}.", symbol);

            return;
        }

        using var scope = _scopeFactory.CreateScope();

        var messageFormatter = scope.ServiceProvider.GetRequiredService<INotificationMessageFormatter>();
        var notificationProcessingService = scope.ServiceProvider.GetRequiredService<INotificationProcessingService>();

        var message = messageFormatter.Format(result.Alert);
        var notificationResult = await notificationProcessingService.ProcessAsync(result.Alert, message, evaluatedAtUtc, cancellationToken);

        _logger.LogInformation("Notification processing completed for {Pair}. Status: {Status}, Priority: {IsPriority}, Reason: {Reason}",
            symbol,
            notificationResult.Status,
            notificationResult.IsPriority,
            notificationResult.Reason);
    }
}