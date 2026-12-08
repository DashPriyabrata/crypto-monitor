using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Domain.Alerts;

public sealed record AlertTrackingState
{
    public required TradingPair Pair { get; init; }

    public required CandleInterval Interval { get; init; }

    public required AlertType Type { get; init; }

    public Guid? CurrentEpisodeId { get; init; }

    public Guid? CurrentAlertId { get; init; }

    public bool HasNotifiedCurrentEpisode { get; init; }

    public DateTimeOffset? EpisodeStartedAtUtc { get; init; }

    public required DateTimeOffset LastEvaluatedAtUtc { get; init; }
}