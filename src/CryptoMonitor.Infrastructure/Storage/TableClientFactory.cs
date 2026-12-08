using Azure.Data.Tables;

namespace CryptoMonitor.Infrastructure.Storage;

public sealed class TableClientFactory(string connectionString)
{
    public TableClient Create(string tableName)
    {
        var client = new TableClient(connectionString, tableName);
        client.CreateIfNotExists();

        return client;
    }
}