using FacioQuo.Stock.Indicators;
using Xunit;

namespace CryptoMonitor.Tests.Indicators;

public class IndicatorCatalogTests
{
    [Fact]
    public void PrintAvailableIndicators()
    {
        var catalog = Catalog.Get();

        var markdown = catalog.ToMarkdownTable();

        Console.WriteLine(markdown);

        Assert.NotEmpty(catalog);
    }
}