using Jarasoft.OrderService.Catalog;

namespace Jarasoft.UnitTests.OrderService;

/// <summary>Catálogo en memoria para probar las reglas sin base de datos.</summary>
internal sealed class FakeCatalogReader(params ProductSnapshot[] products) : IProductCatalogReader
{
    public int Calls { get; private set; }

    public Task<IReadOnlyDictionary<int, ProductSnapshot>> GetByIdsAsync(IReadOnlyCollection<int> productIds, CancellationToken cancellationToken)
    {
        Calls++;
        IReadOnlyDictionary<int, ProductSnapshot> result = products.Where(p => productIds.Contains(p.Id)).ToDictionary(p => p.Id);
        return Task.FromResult(result);
    }
}
