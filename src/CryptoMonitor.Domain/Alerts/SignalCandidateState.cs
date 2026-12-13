using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Domain.Alerts;

public sealed record SignalCandidateState
{
    public required TradingPair Pair { get; init; }

    public required CandleInterval Interval { get; init; }

    public required SignalDirection Direction { get; init; }

    public required int ConsecutiveEvaluations { get; init; }

    public required DateTimeOffset FirstEvaluatedAtUtc { get; init; }

    public required DateTimeOffset LastEvaluatedAtUtc { get; init; }
}