namespace Jarasoft.OrderService.Catalog;

/// <summary>Acceso de solo lectura al catálogo. El servicio interno nunca escribe en la base de datos.</summary>
public interface IProductCatalogReader
{
    Task<IReadOnlyDictionary<int, ProductSnapshot>> GetByIdsAsync(IReadOnlyCollection<int> productIds, CancellationToken cancellationToken);
}
