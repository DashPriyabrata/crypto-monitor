using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Trading;

namespace CryptoMonitor.Analysis.Alerts.Interfaces;

public interface IAlertManager
{
    AlertManagementResult Process(TradeSignal? signal, AlertTrackingState? currentState, DateTimeOffset evaluatedAtUtc);
}