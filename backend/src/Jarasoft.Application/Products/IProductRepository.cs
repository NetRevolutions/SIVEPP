using Jarasoft.Application.Common.Models;
using Jarasoft.Domain.Entities;

namespace Jarasoft.Application.Products;

public interface IProductRepository
{
    /// <summary>Obtiene el producto incluyendo su categoría.</summary>
    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PagedResult<Product>> SearchAsync(ProductFilter filter, CancellationToken cancellationToken = default);
    void Add(Product product);
}
