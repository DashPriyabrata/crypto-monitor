namespace CryptoMonitor.Infrastructure.Storage;

public sealed class StorageOptions
{
    public const string SectionName = "StorageOptions";

    public Dictionary<string, string> Tables { get; set; } = new();
}