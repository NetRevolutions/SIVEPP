using Jarasoft.Application.Common.Models;
using Jarasoft.Domain.Entities;

namespace Jarasoft.Application.Products;

public interface IProductRepository
{
    /// <summary>Obtiene el producto incluyendo su categoría.</summary>
    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PagedResult<Product>> SearchAsync(ProductFilter filter, CancellationToken cancellationToken = default);
    /// <summary>Obtiene (con seguimiento de cambios) los productos indicados, para modificar su stock.</summary>
    Task<IReadOnlyList<Product>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);
    void Add(Product product);
}
