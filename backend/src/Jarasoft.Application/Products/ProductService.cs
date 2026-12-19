using FluentValidation;
using Jarasoft.Application.Categories;
using Jarasoft.Application.Common.Exceptions;
using Jarasoft.Application.Common.Interfaces;
using Jarasoft.Application.Common.Models;
using Jarasoft.Domain.Common;
using Jarasoft.Domain.Entities;

namespace Jarasoft.Application.Products;

public sealed class ProductService(
    IProductRepository products,
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    IValidator<SaveProductRequest> saveValidator,
    IValidator<UpdateProductRequest> updateValidator,
    IValidator<ProductFilter> filterValidator) : IProductService
{
    public async Task<PagedResult<ProductDto>> SearchAsync(ProductFilter filter, CancellationToken cancellationToken = default)
    {
        await filterValidator.ValidateAndThrowAsync(filter, cancellationToken);
        var page = await products.SearchAsync(filter, cancellationToken);
        return new PagedResult<ProductDto>(page.Items.Select(ToDto).ToList(), page.Page, page.PageSize, page.TotalCount);
    }

    public async Task<ProductDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => ToDto(await GetRequiredAsync(id, cancellationToken));

    public async Task<ProductDto> CreateAsync(SaveProductRequest request, CancellationToken cancellationToken = default)
    {
        await saveValidator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureActiveCategoryAsync(request.CategoryId, cancellationToken);

        var product = new Product(request.Name, request.Description, request.Price, request.Stock, request.CategoryId);
        products.Add(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<ProductDto> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var product = await GetRequiredAsync(id, cancellationToken);

        // Detecta cambios ocurridos mientras el usuario editaba (otra edición o una venta que descontó stock).
        // Los que ocurran entre esta lectura y el guardado los detecta el rowversion en SaveChanges.
        if (VersionOf(product) != request.Version)
        {
            throw new ConflictException(
                "El producto cambió desde que lo abriste (otra edición o una venta). Recarga la página y vuelve a aplicar tus cambios.");
        }

        if (product.CategoryId != request.CategoryId)
        {
            await EnsureActiveCategoryAsync(request.CategoryId, cancellationToken);
        }

        product.Update(request.Name, request.Description, request.Price, request.Stock, request.CategoryId);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await GetRequiredAsync(id, cancellationToken);
        product.Deactivate();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task ActivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await GetRequiredAsync(id, cancellationToken);
        await EnsureActiveCategoryAsync(product.CategoryId, cancellationToken);

        product.Activate();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Product> GetRequiredAsync(int id, CancellationToken cancellationToken)
        => await products.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException("El producto", id);

    /// <summary>Regla: un producto solo puede pertenecer (o reactivarse) en una categoría activa.</summary>
    private async Task EnsureActiveCategoryAsync(int categoryId, CancellationToken cancellationToken)
    {
        var category = await categories.GetByIdAsync(categoryId, cancellationToken)
            ?? throw new DomainException($"La categoría con id '{categoryId}' no existe.");

        if (!category.IsActive)
        {
            throw new DomainException($"La categoría '{category.Name}' está inactiva; no admite productos activos.");
        }
    }

    private static ProductDto ToDto(Product p) => new(
        p.Id, p.Name, p.Description, p.Price, p.Stock, p.CategoryId, p.Category?.Name ?? string.Empty,
        p.IsActive, p.CreatedAt, p.CreatedBy, p.UpdatedAt, p.UpdatedBy, VersionOf(p));

    private static string VersionOf(Product p) => Convert.ToBase64String(p.RowVersion);
}
