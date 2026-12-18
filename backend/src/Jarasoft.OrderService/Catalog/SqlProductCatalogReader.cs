using Dapper;
using Microsoft.Data.SqlClient;

namespace Jarasoft.OrderService.Catalog;

/// <summary>
/// Lectura directa y liviana (Dapper) del catálogo. Consulta parametrizada: sin riesgo de SQL injection.
/// </summary>
public sealed class SqlProductCatalogReader(IConfiguration configuration) : IProductCatalogReader
{
    public const string ConnectionStringName = "CatalogDb";

    private const string Sql = """
        SELECT Id, Name, Price, Stock, IsActive
        FROM dbo.Products
        WHERE Id IN @Ids
        """;

    private readonly string _connectionString = configuration.GetConnectionString(ConnectionStringName)
        ?? throw new InvalidOperationException($"Falta la cadena de conexión '{ConnectionStringName}'.");

    public async Task<IReadOnlyDictionary<int, ProductSnapshot>> GetByIdsAsync(
        IReadOnlyCollection<int> productIds, CancellationToken cancellationToken)
    {
        if (productIds.Count == 0)
        {
            return new Dictionary<int, ProductSnapshot>();
        }

        await using var connection = new SqlConnection(_connectionString);
        var rows = await connection.QueryAsync<ProductSnapshot>(
            new CommandDefinition(Sql, new { Ids = productIds }, cancellationToken: cancellationToken));

        return rows.ToDictionary(p => p.Id);
    }
}
