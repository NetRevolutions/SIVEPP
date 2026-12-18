using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Jarasoft.Api.Infrastructure;

/// <summary>Respuesta JSON del endpoint /health con el estado de cada dependencia.</summary>
internal static class HealthCheckResponseWriter
{
    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        var payload = new
        {
            status = report.Status.ToString(),
            durationMs = report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                durationMs = e.Value.Duration.TotalMilliseconds
            })
        };
        return context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}
