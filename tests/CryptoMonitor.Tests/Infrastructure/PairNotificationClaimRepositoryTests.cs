using Azure.Data.Tables;
using CryptoMonitor.Domain.Trading;
using CryptoMonitor.Infrastructure.Notifications.Repositories;

namespace CryptoMonitor.Tests.Infrastructure;

public sealed class PairNotificationClaimRepositoryTests : IDisposable
{
    private readonly TableClient _tableClient;
    private readonly PairNotificationClaimRepository _repository;

    public PairNotificationClaimRepositoryTests()
    {
        var connectionString = "UseDevelopmentStorage=true";
        var tableName = $"pairclaims{Guid.NewGuid():N}";

        _tableClient = new TableClient(connectionString, tableName);
        _tableClient.CreateIfNotExists();

        _repository = new PairNotificationClaimRepository(_tableClient);
    }

    [Fact]
    public async Task TryClaimAsync_NewPair_CreatesClaim()
    {
        var pair = CreatePair("DASH", "USDT");
        var claimedAtUtc = DateTimeOffset.UtcNow;

        var claim = await _repository.TryClaimAsync(
            pair,
            claimedAtUtc,
            TimeSpan.FromMinutes(3));

        Assert.NotNull(claim);
        Assert.Equal(pair, claim.Pair);
        Assert.NotEqual(Guid.Empty, claim.ClaimToken);
        Assert.Equal(claimedAtUtc, claim.ClaimedAtUtc);
        Assert.Equal(claimedAtUtc.AddMinutes(3), claim.ExpiresAtUtc);
    }

    [Fact]
    public async Task TryClaimAsync_ExistingActiveClaim_ReturnsNull()
    {
        var pair = CreatePair("DASH", "USDT");
        var claimedAtUtc = DateTimeOffset.UtcNow;

        var firstClaim = await _repository.TryClaimAsync(
            pair,
            claimedAtUtc,
            TimeSpan.FromMinutes(3));

        Assert.NotNull(firstClaim);

        var secondClaim = await _repository.TryClaimAsync(
            pair,
            claimedAtUtc.AddSeconds(30),
            TimeSpan.FromMinutes(3));

        Assert.Null(secondClaim);
    }

    [Fact]
    public async Task TryClaimAsync_ExpiredClaim_CreatesNewClaim()
    {
        var pair = CreatePair("DASH", "USDT");
        var claimedAtUtc = DateTimeOffset.UtcNow;

        var firstClaim = await _repository.TryClaimAsync(
            pair,
            claimedAtUtc,
            TimeSpan.FromMinutes(1));

        Assert.NotNull(firstClaim);

        var secondClaim = await _repository.TryClaimAsync(
            pair,
            claimedAtUtc.AddMinutes(2),
            TimeSpan.FromMinutes(3));

        Assert.NotNull(secondClaim);
        Assert.Equal(pair, secondClaim.Pair);
        Assert.NotEqual(firstClaim.ClaimToken, secondClaim.ClaimToken);
    }

    [Fact]
    public async Task ReleaseAsync_ClaimNoLongerOwned_DoesNotReleaseCurrentClaim()
    {
        var pair = CreatePair("DASH", "USDT");
        var claimedAtUtc = DateTimeOffset.UtcNow;

        var firstClaim = await _repository.TryClaimAsync(
            pair,
            claimedAtUtc,
            TimeSpan.FromMinutes(1));

        Assert.NotNull(firstClaim);

        // The first claim expires, allowing another execution to take ownership.
        var secondClaim = await _repository.TryClaimAsync(
            pair,
            claimedAtUtc.AddMinutes(2),
            TimeSpan.FromMinutes(3));

        Assert.NotNull(secondClaim);

        // Releasing the old claim must not remove the new owner's claim.
        await _repository.ReleaseAsync(firstClaim);

        var thirdClaim = await _repository.TryClaimAsync(
            pair,
            claimedAtUtc.AddMinutes(2).AddSeconds(30),
            TimeSpan.FromMinutes(3));

        Assert.Null(thirdClaim);
    }

    [Fact]
    public async Task ReleaseAsync_ExistingClaim_AllowsClaimToBeAcquiredAgain()
    {
        var pair = CreatePair("DASH", "USDT");
        var claimedAtUtc = DateTimeOffset.UtcNow;

        var firstClaim = await _repository.TryClaimAsync(
            pair,
            claimedAtUtc,
            TimeSpan.FromMinutes(3));

        Assert.NotNull(firstClaim);

        await _repository.ReleaseAsync(firstClaim);

        var secondClaim = await _repository.TryClaimAsync(
            pair,
            claimedAtUtc.AddSeconds(30),
            TimeSpan.FromMinutes(3));

        Assert.NotNull(secondClaim);
        Assert.Equal(pair, secondClaim.Pair);
        Assert.NotEqual(firstClaim.ClaimToken, secondClaim.ClaimToken);
    }

    [Fact]
    public async Task TryClaimAsync_DifferentPairs_AllowsBothClaims()
    {
        var claimedAtUtc = DateTimeOffset.UtcNow;

        var dashPair = CreatePair("DASH", "USDT");
        var zecPair = CreatePair("ZEC", "USDT");

        var dashClaim = await _repository.TryClaimAsync(
            dashPair,
            claimedAtUtc,
            TimeSpan.FromMinutes(3));

        var zecClaim = await _repository.TryClaimAsync(
            zecPair,
            claimedAtUtc,
            TimeSpan.FromMinutes(3));

        Assert.NotNull(dashClaim);
        Assert.NotNull(zecClaim);

        Assert.Equal(dashPair, dashClaim.Pair);
        Assert.Equal(zecPair, zecClaim.Pair);
    }

    private static TradingPair CreatePair(
        string baseAsset,
        string quoteAsset)
    {
        return new TradingPair
        {
            BaseAsset = baseAsset,
            QuoteAsset = quoteAsset
        };
    }

    public void Dispose()
    {
        _tableClient.Delete();
    }
}
