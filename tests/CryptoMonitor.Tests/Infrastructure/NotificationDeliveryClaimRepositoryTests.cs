using Azure.Data.Tables;
using CryptoMonitor.Infrastructure.Storage.Repositories;

namespace CryptoMonitor.Tests.Infrastructure;

public sealed class NotificationDeliveryClaimRepositoryTests : IDisposable
{
    private readonly TableClient _tableClient;
    private readonly NotificationDeliveryClaimRepository _repository;

    public NotificationDeliveryClaimRepositoryTests()
    {
        var connectionString = "UseDevelopmentStorage=true";
        var tableName = $"notificationclaims{Guid.NewGuid():N}";

        _tableClient = new TableClient(connectionString, tableName);
        _tableClient.CreateIfNotExists();

        _repository = new NotificationDeliveryClaimRepository(_tableClient);
    }

    [Fact]
    public async Task TryClaimAsync_NewAlert_CreatesClaim()
    {
        var alertId = Guid.NewGuid();
        var claimedAtUtc = DateTimeOffset.UtcNow;

        var claim = await _repository.TryClaimAsync(
            alertId,
            claimedAtUtc,
            TimeSpan.FromMinutes(2));

        Assert.NotNull(claim);
        Assert.Equal(alertId, claim.AlertId);
        Assert.NotEqual(Guid.Empty, claim.ClaimToken);
        Assert.Equal(claimedAtUtc, claim.ClaimedAtUtc);
        Assert.Equal(claimedAtUtc.AddMinutes(2), claim.ExpiresAtUtc);
    }

    [Fact]
    public async Task TryClaimAsync_ExistingActiveClaim_ReturnsNull()
    {
        var alertId = Guid.NewGuid();
        var claimedAtUtc = DateTimeOffset.UtcNow;

        var firstClaim = await _repository.TryClaimAsync(
            alertId,
            claimedAtUtc,
            TimeSpan.FromMinutes(2));

        Assert.NotNull(firstClaim);

        var secondClaim = await _repository.TryClaimAsync(
            alertId,
            claimedAtUtc.AddSeconds(30),
            TimeSpan.FromMinutes(2));

        Assert.Null(secondClaim);
    }

    [Fact]
    public async Task TryClaimAsync_ExpiredClaim_CreatesNewClaim()
    {
        var alertId = Guid.NewGuid();
        var claimedAtUtc = DateTimeOffset.UtcNow;

        var firstClaim = await _repository.TryClaimAsync(
            alertId,
            claimedAtUtc,
            TimeSpan.FromMinutes(1));

        Assert.NotNull(firstClaim);

        var secondClaim = await _repository.TryClaimAsync(
            alertId,
            claimedAtUtc.AddMinutes(2),
            TimeSpan.FromMinutes(1));

        Assert.NotNull(secondClaim);
        Assert.NotEqual(firstClaim.ClaimToken, secondClaim.ClaimToken);
        Assert.Equal(alertId, secondClaim.AlertId);
    }

    [Fact]
    public async Task TryClaimAsync_DeliveredAlert_ReturnsNull()
    {
        var alertId = Guid.NewGuid();
        var claimedAtUtc = DateTimeOffset.UtcNow;

        var claim = await _repository.TryClaimAsync(
            alertId,
            claimedAtUtc,
            TimeSpan.FromMinutes(2));

        Assert.NotNull(claim);

        var delivered = await _repository.MarkDeliveredAsync(claim, claimedAtUtc.AddSeconds(10));

        Assert.True(delivered);

        var nextClaim = await _repository.TryClaimAsync(
            alertId,
            claimedAtUtc.AddMinutes(3),
            TimeSpan.FromMinutes(2));

        Assert.Null(nextClaim);
    }

    [Fact]
    public async Task MarkDeliveredAsync_ClaimNoLongerOwned_ReturnsFalse()
    {
        var alertId = Guid.NewGuid();
        var claimedAtUtc = DateTimeOffset.UtcNow;

        var firstClaim = await _repository.TryClaimAsync(
            alertId,
            claimedAtUtc,
            TimeSpan.FromMinutes(1));

        Assert.NotNull(firstClaim);

        // The first claim expires, allowing another execution to take ownership.
        var secondClaim = await _repository.TryClaimAsync(
            alertId,
            claimedAtUtc.AddMinutes(2),
            TimeSpan.FromMinutes(2));

        Assert.NotNull(secondClaim);

        var result = await _repository.MarkDeliveredAsync(firstClaim, claimedAtUtc.AddMinutes(2).AddSeconds(10));

        Assert.False(result);

        // The current owner should still be able to mark delivery.
        var currentOwnerResult = await _repository.MarkDeliveredAsync(secondClaim, claimedAtUtc.AddMinutes(2).AddSeconds(20));

        Assert.True(currentOwnerResult);
    }

    [Fact]
    public async Task ReleaseAsync_ClaimNoLongerOwned_DoesNotReleaseCurrentClaim()
    {
        var alertId = Guid.NewGuid();
        var claimedAtUtc = DateTimeOffset.UtcNow;

        var firstClaim = await _repository.TryClaimAsync(
            alertId,
            claimedAtUtc,
            TimeSpan.FromMinutes(1));

        Assert.NotNull(firstClaim);

        var secondClaim = await _repository.TryClaimAsync(
            alertId,
            claimedAtUtc.AddMinutes(2),
            TimeSpan.FromMinutes(2));

        Assert.NotNull(secondClaim);

        // Releasing the old claim must not remove the new owner's claim.
        await _repository.ReleaseAsync(firstClaim);

        var thirdClaim = await _repository.TryClaimAsync(
            alertId,
            claimedAtUtc.AddMinutes(2).AddSeconds(30),
            TimeSpan.FromMinutes(2));

        Assert.Null(thirdClaim);
    }

    [Fact]
    public async Task ReleaseAsync_ExistingClaim_AllowsClaimToBeAcquiredAgain()
    {
        var alertId = Guid.NewGuid();
        var claimedAtUtc = DateTimeOffset.UtcNow;

        var firstClaim = await _repository.TryClaimAsync(
            alertId,
            claimedAtUtc,
            TimeSpan.FromMinutes(2));

        Assert.NotNull(firstClaim);

        await _repository.ReleaseAsync(firstClaim);

        var secondClaim = await _repository.TryClaimAsync(
            alertId,
            claimedAtUtc.AddSeconds(30),
            TimeSpan.FromMinutes(2));

        Assert.NotNull(secondClaim);
        Assert.Equal(alertId, secondClaim.AlertId);
        Assert.NotEqual(firstClaim.ClaimToken, secondClaim.ClaimToken);
    }

    public void Dispose()
    {
        _tableClient.Delete();
    }
}
