using FluentValidation;
using Jarasoft.Application.Common.Exceptions;
using Jarasoft.Application.Common.Interfaces;
using Jarasoft.Domain.Entities;

namespace Jarasoft.Application.Categories;

public sealed class CategoryService(
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    IValidator<SaveCategoryRequest> validator) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryDto>> ListAsync(bool includeInactive, CancellationToken cancellationToken = default)
    {
        var items = await categories.ListAsync(includeInactive, cancellationToken);
        return items.Select(ToDto).ToList();
    }

    public async Task<CategoryDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => ToDto(await GetRequiredAsync(id, cancellationToken));

    public async Task<CategoryDto> CreateAsync(SaveCategoryRequest request, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureUniqueNameAsync(request.Name, null, cancellationToken);

        var category = new Category(request.Name);
        categories.Add(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToDto(category);
    }

    public async Task<CategoryDto> UpdateAsync(int id, SaveCategoryRequest request, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var category = await GetRequiredAsync(id, cancellationToken);
        await EnsureUniqueNameAsync(request.Name, id, cancellationToken);

        category.Rename(request.Name);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToDto(category);
    }

    public async Task DeactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await GetRequiredAsync(id, cancellationToken);
        var hasActiveProducts = await categories.HasActiveProductsAsync(id, cancellationToken);

        category.Deactivate(hasActiveProducts);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task ActivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await GetRequiredAsync(id, cancellationToken);
        category.Activate();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Category> GetRequiredAsync(int id, CancellationToken cancellationToken)
        => await categories.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException("La categoría", id);

    private async Task EnsureUniqueNameAsync(string name, int? excludeId, CancellationToken cancellationToken)
    {
        if (await categories.ExistsByNameAsync(name.Trim(), excludeId, cancellationToken))
        {
            throw new ConflictException($"Ya existe una categoría con el nombre '{name.Trim()}'.");
        }
    }

    private static CategoryDto ToDto(Category c)
        => new(c.Id, c.Name, c.IsActive, c.CreatedAt, c.CreatedBy, c.UpdatedAt, c.UpdatedBy);
}
