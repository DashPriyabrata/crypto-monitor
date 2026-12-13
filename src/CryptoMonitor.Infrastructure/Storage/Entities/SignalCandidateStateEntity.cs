namespace CryptoMonitor.Infrastructure.Storage.Entities;

public sealed class SignalCandidateStateEntity : TableStorageEntity
{
    public string Direction { get; set; } = string.Empty;

    public int ConsecutiveEvaluations { get; set; }

    public DateTimeOffset FirstEvaluatedAtUtc { get; set; }

    public DateTimeOffset LastEvaluatedAtUtc { get; set; }
}