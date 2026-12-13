using Azure.Data.Tables;
using CryptoMonitor.Analysis.Alerts.Interfaces;
using CryptoMonitor.Analysis.MarketData.Interfaces;
using CryptoMonitor.Analysis.Notifications.Interfaces;
using CryptoMonitor.Infrastructure.Notifications.Repositories;
using CryptoMonitor.Infrastructure.Storage.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CryptoMonitor.Infrastructure.Storage;

public static class DependencyInjection
{
    private static readonly string[] RequiredTables =
    [
        StorageTableNames.AlertTrackingStates,
        StorageTableNames.PairNotificationStates,
        StorageTableNames.DailyNotificationBudgets,
        StorageTableNames.NotificationDeliveryClaims,
        StorageTableNames.PairNotificationClaims,
        StorageTableNames.MarketCandles,
        StorageTableNames.SignalCandidateStates
    ];

    public static IServiceCollection AddStorage(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Storage")
            ?? throw new InvalidOperationException("Storage connection string is not configured.");

        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .Validate(HasRequiredTables, "One or more required storage table names are missing or invalid.")
            .ValidateOnStart();

        services.AddSingleton(new TableClientFactory(connectionString));

        services.AddSingleton<IAlertTrackingStateRepository>(sp => new AlertTrackingStateRepository(
                CreateTableClient(sp, StorageTableNames.AlertTrackingStates)));
        services.AddSingleton<ISignalCandidateStateRepository>(sp => new SignalCandidateStateRepository(
                CreateTableClient(sp, StorageTableNames.SignalCandidateStates)));

        services.AddSingleton<IPairNotificationClaimRepository>(sp => new PairNotificationClaimRepository(
                CreateTableClient(sp, StorageTableNames.PairNotificationClaims)));

        services.AddScoped<IPairNotificationStateRepository>(sp => new PairNotificationStateRepository(
                CreateTableClient(sp, StorageTableNames.PairNotificationStates)));

        services.AddSingleton<IDailyNotificationBudgetRepository>(sp => new DailyNotificationBudgetRepository(
                CreateTableClient(sp, StorageTableNames.DailyNotificationBudgets)));

        services.AddSingleton<INotificationDeliveryClaimRepository>(sp => new NotificationDeliveryClaimRepository(
                CreateTableClient(sp, StorageTableNames.NotificationDeliveryClaims)));

        services.AddSingleton<IMarketCandleRepository>(sp => new MarketCandleRepository(
                CreateTableClient(sp, StorageTableNames.MarketCandles)));

        return services;
    }

    private static bool HasRequiredTables(StorageOptions options)
    {
        return RequiredTables.All(tableKey => options.Tables.TryGetValue(tableKey, out var tableName) && !string.IsNullOrWhiteSpace(tableName));
    }

    private static TableClient CreateTableClient(IServiceProvider serviceProvider, string tableKey)
    {
        var factory = serviceProvider.GetRequiredService<TableClientFactory>();
        var options = serviceProvider.GetRequiredService<IOptions<StorageOptions>>().Value;

        if (!options.Tables.TryGetValue(tableKey, out var tableName) || string.IsNullOrWhiteSpace(tableName))
        {
            throw new InvalidOperationException($"Storage table configuration '{tableKey}' is missing.");
        }

        return factory.Create(tableName);
    }
}