using CryptoMonitor.Analysis.Alerts.Interfaces;
using CryptoMonitor.Analysis.Alerts.Services;
using CryptoMonitor.Analysis.Configuration;
using CryptoMonitor.Analysis.Indicators.Interfaces;
using CryptoMonitor.Analysis.Indicators.Services;
using CryptoMonitor.Analysis.MarketTrend.Interfaces;
using CryptoMonitor.Analysis.MarketTrend.Services;
using CryptoMonitor.Analysis.Notifications.Interfaces;
using CryptoMonitor.Analysis.Notifications.Services;
using CryptoMonitor.Analysis.PriceAction.Interfaces;
using CryptoMonitor.Analysis.PriceAction.Services;
using CryptoMonitor.Analysis.Signals.Interfaces;
using CryptoMonitor.Analysis.Signals.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CryptoMonitor.Analysis;

public static class DependencyInjection
{
    public static IServiceCollection AddAnalysis(this IServiceCollection services)
    {
        services.AddSingleton(new IndicatorConfiguration());

        services.AddSingleton<IExponentialMovingAverageCalculator, ExponentialMovingAverageCalculator>();
        services.AddSingleton<IRelativeStrengthIndexCalculator, RelativeStrengthIndexCalculator>();
        services.AddSingleton<IMacdCalculator, MacdCalculator>();
        services.AddSingleton<IVolumeCalculator, VolumeCalculator>();
        services.AddSingleton<IAverageTrueRangeCalculator, AverageTrueRangeCalculator>();
        services.AddSingleton<IAdxCalculator, AdxCalculator>();
        services.AddSingleton<IObvCalculator, ObvCalculator>();
        services.AddSingleton<IBollingerBandsCalculator, BollingerBandsCalculator>();
        services.AddSingleton<ISupportResistanceCalculator, SupportResistanceCalculator>();
        services.AddSingleton<IPriceActionCalculator, PriceActionCalculator>();
        services.AddSingleton<IMarketIndicatorCalculator, MarketIndicatorCalculator>();
        services.AddSingleton<IMarketTrendCalculator, MarketTrendCalculator>();

        services.AddSingleton<ISignalGenerator, SignalGenerator>();
        services.AddSingleton<ISignalPersistenceService, SignalPersistenceService>();
        services.AddSingleton<IAlertManager, AlertManager>();

        services.AddSingleton<IAlertProcessingService, AlertProcessingService>();
        services.AddSingleton<INotificationPolicy, NotificationPolicy>();
        services.AddScoped<INotificationProcessingService, NotificationProcessingService>();

        return services;
    }
}