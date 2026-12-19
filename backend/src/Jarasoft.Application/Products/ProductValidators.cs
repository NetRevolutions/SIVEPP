using FluentValidation;
using Jarasoft.Application.Common;
using Jarasoft.Domain.Entities;

namespace Jarasoft.Application.Products;

public sealed class SaveProductRequestValidator : AbstractValidator<SaveProductRequest>
{
    public SaveProductRequestValidator()
    {
        RuleFor(r => r.Name)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(Product.NameMaxLength).WithMessage($"El nombre no puede superar {Product.NameMaxLength} caracteres.");
        RuleFor(r => r.Description)
            .MaximumLength(Product.DescriptionMaxLength).WithMessage($"La descripción no puede superar {Product.DescriptionMaxLength} caracteres.");
        RuleFor(r => r.Price)
            .GreaterThan(0).WithMessage("El precio debe ser mayor a cero.")
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("El precio admite como máximo 2 decimales.");
        RuleFor(r => r.Stock).GreaterThanOrEqualTo(0).WithMessage("El stock no puede ser negativo.");
        RuleFor(r => r.CategoryId).GreaterThan(0).WithMessage("La categoría es obligatoria.");
    }
}

public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        Include(new SaveProductRequestValidator());
        RuleFor(r => r.Version)
            .NotEmpty().WithMessage("La versión del producto es obligatoria; vuelve a cargar el producto.");
    }
}

public sealed class ProductFilterValidator : AbstractValidator<ProductFilter>
{
    public ProductFilterValidator()
    {
        this.ValidatePaging();
        RuleFor(f => f.Search).MaximumLength(Product.NameMaxLength);
    }
}
