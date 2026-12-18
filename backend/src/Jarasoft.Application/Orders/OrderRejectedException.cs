using Jarasoft.Contracts.OrderProcessing;

namespace Jarasoft.Application.Orders;

/// <summary>El servicio interno rechazó la orden por reglas de negocio (HTTP 422 con el detalle de errores).</summary>
public sealed class OrderRejectedException(IReadOnlyList<OrderValidationError> errors)
    : Exception("La orden no cumple las reglas de negocio.")
{
    public IReadOnlyList<OrderValidationError> Errors { get; } = errors;
}
