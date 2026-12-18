namespace Jarasoft.Contracts;

/// <summary>
/// Convenciones de comunicación entre la API principal y el servicio interno.
/// Compartidas para que ambos lados usen exactamente los mismos nombres.
/// </summary>
public static class InternalApi
{
    /// <summary>Header con la clave compartida que autentica a la API principal ante el servicio interno.</summary>
    public const string ApiKeyHeader = "X-Internal-Api-Key";

    /// <summary>Header que permite seguir una misma solicitud a través de ambos servicios.</summary>
    public const string CorrelationIdHeader = "X-Correlation-Id";

    public static class Routes
    {
        public const string ProcessOrder = "/internal/orders/process";
    }
}
