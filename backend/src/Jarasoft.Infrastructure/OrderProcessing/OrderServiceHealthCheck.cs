using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Jarasoft.Infrastructure.OrderProcessing;

/// <summary>Comprueba que el servicio interno esté arriba (consulta su endpoint /health).</summary>
public sealed class OrderServiceHealthCheck(IHttpClientFactory httpClientFactory) : IHealthCheck
{
    public const string HttpClientName = "order-service-health";

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClientFactory.CreateClient(HttpClientName).GetAsync("/health", cancellationToken);
            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy($"El servicio interno respondió {(int)response.StatusCode}.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("El servicio interno no responde.", ex);
        }
    }
}
