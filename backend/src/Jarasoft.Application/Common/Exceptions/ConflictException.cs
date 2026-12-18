namespace Jarasoft.Application.Common.Exceptions;

/// <summary>La operación entra en conflicto con el estado actual del recurso (HTTP 409).</summary>
public sealed class ConflictException(string message) : Exception(message);
