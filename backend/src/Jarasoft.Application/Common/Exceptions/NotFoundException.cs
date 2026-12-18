namespace Jarasoft.Application.Common.Exceptions;

/// <summary>El recurso solicitado no existe (HTTP 404).</summary>
public sealed class NotFoundException(string resource, object key)
    : Exception($"{resource} con id '{key}' no existe.");
