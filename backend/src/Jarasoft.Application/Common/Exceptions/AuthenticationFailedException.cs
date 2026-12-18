namespace Jarasoft.Application.Common.Exceptions;

/// <summary>Credenciales inválidas o cuenta bloqueada (HTTP 401).</summary>
public sealed class AuthenticationFailedException(string message) : Exception(message);
