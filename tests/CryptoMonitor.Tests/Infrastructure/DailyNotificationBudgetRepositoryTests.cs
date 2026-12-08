using Azure.Data.Tables;
using CryptoMonitor.Infrastructure.Storage.Repositories;

namespace CryptoMonitor.Tests.Infrastructure;

public sealed class DailyNotificationBudgetRepositoryTests : IDisposable
{
    private readonly TableClient _tableClient;
    private readonly DailyNotificationBudgetRepository _repository;

    public DailyNotificationBudgetRepositoryTests()
    {
        var connectionString = "UseDevelopmentStorage=true";
        var tableName = $"dailybudget{Guid.NewGuid():N}";

        _tableClient = new TableClient(connectionString, tableName);
        _tableClient.CreateIfNotExists();

        _repository = new DailyNotificationBudgetRepository(_tableClient);
    }

    [Fact]
    public async Task TryConsumeAsync_FirstNotification_CreatesBudget()
    {
        var date = new DateOnly(2026, 11, 25);
        var consumedAt = new DateTimeOffset(2026, 11, 25, 10, 0, 0, TimeSpan.Zero);

        var result = await _repository.TryConsumeAsync(date, dailyLimit: 12, consumedAt);

        Assert.NotNull(result);
        Assert.Equal(date, result.DateUtc);
        Assert.Equal(1, result.OrdinaryNotificationsSent);
        Assert.Equal(12, result.DailyLimit);
        Assert.Equal(consumedAt, result.LastUpdatedAtUtc);
    }

    [Fact]
    public async Task TryConsumeAsync_ExistingBudget_IncrementsCount()
    {
        var date = new DateOnly(2026, 11, 25);
        var firstTime = new DateTimeOffset(2026, 11, 25, 10, 0, 0, TimeSpan.Zero);
        var secondTime = firstTime.AddMinutes(5);

        await _repository.TryConsumeAsync(date, 12, firstTime);

        var result = await _repository.TryConsumeAsync(date, 12, secondTime);

        Assert.NotNull(result);
        Assert.Equal(2, result.OrdinaryNotificationsSent);
        Assert.Equal(secondTime, result.LastUpdatedAtUtc);
    }

    [Fact]
    public async Task TryConsumeAsync_DailyLimitReached_ReturnsNull()
    {
        var date = new DateOnly(2026, 11, 25);
        var consumedAt = new DateTimeOffset(2026, 11, 25, 10, 0, 0, TimeSpan.Zero);

        await _repository.TryConsumeAsync(date, dailyLimit: 2, consumedAt);

        await _repository.TryConsumeAsync(date, dailyLimit: 2, consumedAt.AddMinutes(5));

        var result = await _repository.TryConsumeAsync(date, dailyLimit: 2, consumedAt.AddMinutes(10));

        Assert.Null(result);

        var storedState = await _repository.GetAsync(date);

        Assert.NotNull(storedState);
        Assert.Equal(2, storedState.OrdinaryNotificationsSent);
    }

    [Fact]
    public async Task TryConsumeAsync_DifferentDate_CreatesSeparateBudget()
    {
        var firstDate = new DateOnly(2026, 11, 25);
        var secondDate = new DateOnly(2026, 11, 26);

        var consumedAt = new DateTimeOffset(2026, 11, 25, 23, 55, 0, TimeSpan.Zero);

        await _repository.TryConsumeAsync(firstDate, 12, consumedAt);

        var result = await _repository.TryConsumeAsync(secondDate, 12, consumedAt.AddMinutes(10));

        Assert.NotNull(result);
        Assert.Equal(secondDate, result.DateUtc);
        Assert.Equal(1, result.OrdinaryNotificationsSent);

        var firstState = await _repository.GetAsync(firstDate);
        var secondState = await _repository.GetAsync(secondDate);

        Assert.NotNull(firstState);
        Assert.NotNull(secondState);
        Assert.Equal(1, firstState.OrdinaryNotificationsSent);
        Assert.Equal(1, secondState.OrdinaryNotificationsSent);
    }

    [Fact]
    public async Task TryConsumeAsync_ConcurrentConsumption_DoesNotExceedDailyLimit()
    {
        var date = new DateOnly(2026, 11, 25);
        var consumedAt = new DateTimeOffset(2026, 11, 25, 10, 0, 0, TimeSpan.Zero);

        // Consume the first slot. One slot remains.
        await _repository.TryConsumeAsync(date, dailyLimit: 2, consumedAt);

        // Both executions attempt to consume the final slot.
        var firstTask = _repository.TryConsumeAsync(date, dailyLimit: 2, consumedAt.AddMinutes(1));

        var secondTask = _repository.TryConsumeAsync(date, dailyLimit: 2, consumedAt.AddMinutes(1));

        var results = await Task.WhenAll(firstTask, secondTask);

        Assert.Single(results, result => result is not null);
        Assert.Single(results, result => result is null);

        var storedState = await _repository.GetAsync(date);

        Assert.NotNull(storedState);
        Assert.Equal(2, storedState.OrdinaryNotificationsSent);
    }

    [Fact]
    public async Task GetAsync_NonExistingDate_ReturnsNull()
    {
        var result = await _repository.GetAsync(new DateOnly(2026, 11, 25));

        Assert.Null(result);
    }

    [Fact]
    public async Task TryConsumeAsync_InvalidDailyLimit_ThrowsArgumentOutOfRangeException()
    {
        var exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _repository.TryConsumeAsync(new DateOnly(2026, 11, 25), dailyLimit: 0, DateTimeOffset.UtcNow));

        Assert.Equal("dailyLimit", exception.ParamName);
    }

    public void Dispose()
    {
        _tableClient.Delete();
    }
}
