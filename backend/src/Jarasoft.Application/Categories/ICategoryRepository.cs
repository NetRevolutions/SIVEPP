using Jarasoft.Domain.Entities;

namespace Jarasoft.Application.Categories;

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Category>> ListAsync(bool includeInactive, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> HasActiveProductsAsync(int categoryId, CancellationToken cancellationToken = default);
    void Add(Category category);
}
