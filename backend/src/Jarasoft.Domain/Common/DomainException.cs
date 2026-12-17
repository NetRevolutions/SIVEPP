namespace Jarasoft.Domain.Common;

/// <summary>
/// Violación de una regla de negocio. La API la traduce a una respuesta HTTP funcional (4xx).
/// </summary>
public class DomainException(string message) : Exception(message);
