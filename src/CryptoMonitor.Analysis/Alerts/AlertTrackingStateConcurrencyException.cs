namespace CryptoMonitor.Analysis.Alerts;

public sealed class AlertTrackingStateConcurrencyException(string message, Exception? innerException = null) : Exception(message, innerException)
{
}