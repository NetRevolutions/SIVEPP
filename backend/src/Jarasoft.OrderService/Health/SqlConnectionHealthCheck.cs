using Jarasoft.OrderService.Catalog;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Jarasoft.OrderService.Health;

/// <summary>Verifica que el servicio pueda abrir conexión con la base de datos del catálogo.</summary>
public sealed class SqlConnectionHealthCheck(IConfiguration configuration) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = new SqlConnection(configuration.GetConnectionString(SqlProductCatalogReader.ConnectionStringName));
            await connection.OpenAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("No se pudo conectar a la base de datos del catálogo.", ex);
        }
    }
}
