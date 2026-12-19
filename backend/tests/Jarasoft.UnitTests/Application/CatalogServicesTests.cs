using Jarasoft.Application.Categories;
using Jarasoft.Application.Common.Exceptions;
using Jarasoft.Application.Common.Interfaces;
using Jarasoft.Application.Products;
using Jarasoft.Domain.Common;
using Jarasoft.Domain.Entities;
using NSubstitute;

namespace Jarasoft.UnitTests.Application;

public class CatalogServicesTests
{
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    [Fact]
    public async Task DeactivateCategory_WithActiveProducts_IsRejectedAndNotSaved()
    {
        _categories.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(new Category("Bebidas"));
        _categories.HasActiveProductsAsync(1, Arg.Any<CancellationToken>()).Returns(true);
        var sut = new CategoryService(_categories, _unitOfWork, new SaveCategoryRequestValidator());

        await Assert.ThrowsAsync<DomainException>(() => sut.DeactivateAsync(1));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateCategory_WithDuplicatedName_ThrowsConflict()
    {
        _categories.ExistsByNameAsync("Bebidas", null, Arg.Any<CancellationToken>()).Returns(true);
        var sut = new CategoryService(_categories, _unitOfWork, new SaveCategoryRequestValidator());

        await Assert.ThrowsAsync<ConflictException>(() => sut.CreateAsync(new SaveCategoryRequest(" Bebidas ")));
    }

    [Fact]
    public async Task CreateProduct_InInactiveCategory_IsRejected()
    {
        var inactive = new Category("Temporada");
        inactive.Deactivate(hasActiveProducts: false);
        _categories.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(inactive);
        var sut = CreateProductService();

        var ex = await Assert.ThrowsAsync<DomainException>(
            () => sut.CreateAsync(new SaveProductRequest("Panetón", null, 25m, 10, 5)));

        Assert.Contains("inactiva", ex.Message);
        _products.DidNotReceive().Add(Arg.Any<Product>());
    }

    [Fact]
    public async Task CreateProduct_WithInvalidData_ThrowsValidationErrorsForEachField()
    {
        var sut = CreateProductService();

        var ex = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
            () => sut.CreateAsync(new SaveProductRequest("", null, -1m, -1, 0)));

        Assert.Equal(
            ["CategoryId", "Name", "Price", "Stock"],
            ex.Errors.Select(e => e.PropertyName).Distinct().Order());
    }

    [Fact]
    public async Task UpdateProduct_WithOutdatedVersion_ThrowsConflictAndDoesNotSave()
    {
        _products.GetByIdAsync(7, Arg.Any<CancellationToken>()).Returns(new Product("Café", null, 20m, 10, 1));

        await Assert.ThrowsAsync<ConflictException>(() => CreateProductService().UpdateAsync(
            7, new UpdateProductRequest("Café", null, 30m, 10, 1, "version-anterior")));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private ProductService CreateProductService() => new(_products, _categories, _unitOfWork,
        new SaveProductRequestValidator(), new UpdateProductRequestValidator(), new ProductFilterValidator());
}
