using FluentValidation;
using Jarasoft.Domain.Entities;

namespace Jarasoft.Application.Categories;

public sealed class SaveCategoryRequestValidator : AbstractValidator<SaveCategoryRequest>
{
    public SaveCategoryRequestValidator()
    {
        RuleFor(r => r.Name)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(Category.NameMaxLength).WithMessage($"El nombre no puede superar {Category.NameMaxLength} caracteres.");
    }
}
