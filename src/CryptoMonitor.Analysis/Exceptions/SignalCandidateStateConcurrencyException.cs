namespace CryptoMonitor.Analysis.Exceptions;

public sealed class SignalCandidateStateConcurrencyException(string message, Exception innerException) : Exception(message, innerException)
{
}