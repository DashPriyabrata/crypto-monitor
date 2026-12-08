using CryptoMonitor.Analysis.MarketData.Interfaces;
using CryptoMonitor.Analysis.Notifications;
using CryptoMonitor.Analysis.Notifications.Interfaces;
using CryptoMonitor.Infrastructure.MarketData.Binance;
using CryptoMonitor.Infrastructure.Notifications;
using CryptoMonitor.Infrastructure.Notifications.Services;
using CryptoMonitor.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Telegram.Bot;

namespace CryptoMonitor.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddStorage(configuration);

        #region Notification Options
        services.AddOptions<NotificationOptions>().Bind(configuration.GetSection(NotificationOptions.SectionName))
            .Validate(options => options.DailyOrdinaryLimit > 0,
                "DailyOrdinaryLimit must be greater than zero.")
            .Validate(options => options.OrdinaryCooldownMinutes > 0,
                "OrdinaryCooldownMinutes must be greater than zero.")
            .Validate(options => options.DeliveryClaimLeaseMinutes > 0,
                "DeliveryClaimLeaseMinutes must be greater than zero.")
            .Validate(options => options.PairNotificationLeaseMinutes > 0,
                "PairNotificationLeaseMinutes must be greater than zero.")
            .ValidateOnStart();
        #endregion

        #region Telegram
        services.AddOptions<TelegramOptions>().Bind(configuration.GetSection(TelegramOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.BotToken),
                "Telegram bot token is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.ChatId),
                "Telegram chat ID is required.")
            .ValidateOnStart();

        services.AddSingleton<ITelegramBotClient>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<TelegramOptions>>().Value;

            return new TelegramBotClient(options.BotToken);
        });
        services.AddScoped<ITelegramNotificationSender, TelegramNotificationSender>();
        #endregion

        #region Message Formatter
        services.AddOptions<NotificationMessageOptions>().Bind(configuration.GetSection(NotificationMessageOptions.SectionName))
        .Validate(options => !string.IsNullOrWhiteSpace(options.TimeZoneId), "Notification message timezone is required.")
        .Validate(options => IsValidTimeZone(options.TimeZoneId), "Notification message timezone must be a valid timezone identifier.")
        .ValidateOnStart();

        services.AddScoped<INotificationMessageFormatter, TelegramNotificationMessageFormatter>();
        #endregion

        services.AddHttpClient<IMarketDataSource, BinanceMarketDataSource>(client =>
        {
            client.BaseAddress = new Uri(Constants.Binance.BaseUrl);
        });

        return services;
    }

    private static bool IsValidTimeZone(string timeZoneId)
    {
        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }
}