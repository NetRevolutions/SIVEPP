using Jarasoft.Application.Categories;
using Jarasoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Jarasoft.Infrastructure.Persistence.Repositories;

public sealed class CategoryRepository(AppDbContext context) : ICategoryRepository
{
    public Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Category>> ListAsync(bool includeInactive, CancellationToken cancellationToken = default)
        => await context.Categories
            .AsNoTracking()
            .Where(c => includeInactive || c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default)
        => context.Categories.AnyAsync(c => c.Name == name && (excludeId == null || c.Id != excludeId), cancellationToken);

    public Task<bool> HasActiveProductsAsync(int categoryId, CancellationToken cancellationToken = default)
        => context.Products.AnyAsync(p => p.CategoryId == categoryId && p.IsActive, cancellationToken);

    public void Add(Category category) => context.Categories.Add(category);
}
