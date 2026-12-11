using CryptoMonitor.Functions.Configuration;

namespace CryptoMonitor.Tests.Configuration;

public sealed class MarketMonitorOptionsTests
{
    [Fact]
    public void ParsedBaseAssets_WithMultipleAssets_ReturnsAllAssets()
    {
        var options = new MarketMonitorOptions
        {
            BaseAssets = "DASH,ZEC,BTC"
        };

        Assert.Equal(["DASH", "ZEC", "BTC"], options.ParsedBaseAssets);
    }

    [Fact]
    public void ParsedBaseAssets_WithWhitespace_TrimsEntries()
    {
        var options = new MarketMonitorOptions
        {
            BaseAssets = " DASH , ZEC , BTC "
        };

        Assert.Equal(["DASH", "ZEC", "BTC"], options.ParsedBaseAssets);
    }

    [Fact]
    public void ParsedBaseAssets_WithDuplicates_RemovesDuplicatesCaseInsensitively()
    {
        var options = new MarketMonitorOptions
        {
            BaseAssets = "DASH,ZEC,dash,BTC,ZEC"
        };

        Assert.Equal(["DASH", "ZEC", "BTC"], options.ParsedBaseAssets);
    }

    [Fact]
    public void ParsedBaseAssets_WithEmptyEntries_IgnoresEmptyEntries()
    {
        var options = new MarketMonitorOptions
        {
            BaseAssets = "DASH,,ZEC,"
        };

        Assert.Equal(["DASH", "ZEC"], options.ParsedBaseAssets);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ParsedBaseAssets_WithEmptyConfiguration_ReturnsEmptyCollection(string baseAssets)
    {
        var options = new MarketMonitorOptions
        {
            BaseAssets = baseAssets
        };

        Assert.Empty(options.ParsedBaseAssets);
    }


    [Fact]
    public void HasValidBaseAssets_WithValidAssets_ReturnsTrue()
    {
        var options = new MarketMonitorOptions
        {
            BaseAssets = "DASH,ZEC,BTC,1000PEPE"
        };

        Assert.True(options.HasValidBaseAssets);
    }

    [Fact]
    public void HasValidBaseAssets_WithInvalidCharacters_ReturnsFalse()
    {
        var options = new MarketMonitorOptions
        {
            BaseAssets = "DASH,BTC-USD,ZEC"
        };

        Assert.False(options.HasValidBaseAssets);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(",,")]
    public void HasValidBaseAssets_WithNoAssets_ReturnsFalse(string baseAssets)
    {
        var options = new MarketMonitorOptions
        {
            BaseAssets = baseAssets
        };

        Assert.False(options.HasValidBaseAssets);
    }

}
