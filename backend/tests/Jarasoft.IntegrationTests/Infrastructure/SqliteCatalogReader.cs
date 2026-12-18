extern alias OrderServiceHost;

using Jarasoft.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OrderServiceHost::Jarasoft.OrderService.Catalog;

namespace Jarasoft.IntegrationTests.Infrastructure;

/// <summary>
/// Lector del catálogo para el servicio interno en pruebas: consulta la misma base SQLite
/// en memoria que usa la API principal, de modo que ambos servicios ven el mismo stock.
/// </summary>
internal sealed class SqliteCatalogReader(SqliteConnection connection) : IProductCatalogReader
{
    public async Task<IReadOnlyDictionary<int, ProductSnapshot>> GetByIdsAsync(
        IReadOnlyCollection<int> productIds, CancellationToken cancellationToken)
    {
        await using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        return await context.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .Select(p => new ProductSnapshot(p.Id, p.Name, p.Price, p.Stock, p.IsActive))
            .ToDictionaryAsync(p => p.Id, cancellationToken);
    }
}
