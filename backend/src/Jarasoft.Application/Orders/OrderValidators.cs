using FluentValidation;
using Jarasoft.Application.Common;

namespace Jarasoft.Application.Orders;

/// <summary>
/// Validación de formato del request. Las reglas de negocio (orden sin ítems, cantidades, stock)
/// las resuelve el servicio interno, que es su único responsable.
/// </summary>
public sealed class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        RuleFor(r => r.Items).NotNull().WithMessage("La lista de ítems es obligatoria.");
        RuleForEach(r => r.Items).ChildRules(item =>
            item.RuleFor(i => i.ProductId).GreaterThan(0).WithMessage("El producto es obligatorio."));
    }
}

public sealed class OrderFilterValidator : AbstractValidator<OrderFilter>
{
    public OrderFilterValidator()
    {
        this.ValidatePaging();
        RuleFor(f => f)
            .Must(f => f.FromDate is null || f.ToDate is null || f.FromDate <= f.ToDate)
            .WithName("FromDate")
            .WithMessage("La fecha inicial no puede ser mayor que la fecha final.");
    }
}
