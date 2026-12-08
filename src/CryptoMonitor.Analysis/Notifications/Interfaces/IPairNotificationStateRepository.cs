using CryptoMonitor.Domain.Notifications;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Analysis.Notifications.Interfaces;

public interface IPairNotificationStateRepository
{
    Task<PairNotificationState?> GetAsync(TradingPair pair, CancellationToken cancellationToken = default);

    Task SaveAsync(PairNotificationState state, CancellationToken cancellationToken = default);
}
