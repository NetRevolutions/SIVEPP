using FluentValidation;

namespace Jarasoft.Application.Common;

internal static class PagedQueryValidationExtensions
{
    public static void ValidatePaging<T>(this AbstractValidator<T> validator) where T : Models.PagedQuery
    {
        validator.RuleFor(q => q.Page).GreaterThanOrEqualTo(1).WithMessage("La página debe ser mayor o igual a 1.");
        validator.RuleFor(q => q.PageSize).InclusiveBetween(1, Models.PagedQuery.MaxPageSize)
            .WithMessage($"El tamaño de página debe estar entre 1 y {Models.PagedQuery.MaxPageSize}.");
    }
}
