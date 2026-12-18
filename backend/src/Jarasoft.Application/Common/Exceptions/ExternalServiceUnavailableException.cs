namespace Jarasoft.Application.Common.Exceptions;

/// <summary>Un servicio del que depende el flujo no respondió correctamente (HTTP 503).</summary>
public sealed class ExternalServiceUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
