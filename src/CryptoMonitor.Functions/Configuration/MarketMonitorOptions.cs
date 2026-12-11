using System.Text.RegularExpressions;

namespace CryptoMonitor.Functions.Configuration;

public sealed class MarketMonitorOptions
{
    public const string SectionName = "MarketMonitorOptions";

    public string BaseAssets { get; init; } = "DASH,ZEC";

    public IReadOnlyList<string> ParsedBaseAssets => BaseAssets.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                                    .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public bool HasValidBaseAssets => ParsedBaseAssets.Count > 0 && ParsedBaseAssets.All(asset => Regex.IsMatch(asset, "^[A-Za-z0-9]+$"));
}
