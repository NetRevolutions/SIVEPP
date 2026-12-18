using Jarasoft.Contracts;
using Serilog.Context;

namespace Jarasoft.Api.Infrastructure;

/// <summary>
/// Asigna un id de correlación a cada solicitud (o reutiliza el recibido si es válido),
/// lo agrega a todos los logs y lo devuelve en la respuesta. El cliente HTTP hacia el servicio
/// interno lo propaga, de modo que una orden puede seguirse en los logs de ambos servicios.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    private const int MaxLength = 64;

    public async Task InvokeAsync(HttpContext context)
    {
        var incoming = context.Request.Headers[InternalApi.CorrelationIdHeader].FirstOrDefault();
        var correlationId = IsValid(incoming) ? incoming! : Guid.NewGuid().ToString("N");

        context.TraceIdentifier = correlationId;
        context.Response.Headers[InternalApi.CorrelationIdHeader] = correlationId;

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }

    // Evita inyección de valores arbitrarios en logs/headers.
    private static bool IsValid(string? value)
        => !string.IsNullOrWhiteSpace(value) && value.Length <= MaxLength && value.All(c => char.IsLetterOrDigit(c) || c is '-' or '_');
}
