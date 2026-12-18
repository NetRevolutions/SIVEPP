namespace Jarasoft.Contracts.OrderProcessing;

/// <summary>
/// Resultado del procesamiento. Si <see cref="IsValid"/> es false, <see cref="Errors"/> explica por qué
/// la orden no puede registrarse y no se devuelven importes.
/// </summary>
public sealed record ProcessOrderResponse(
    bool IsValid,
    IReadOnlyList<ProcessedOrderLine> Lines,
    decimal Total,
    IReadOnlyList<OrderValidationError> Errors)
{
    public static ProcessOrderResponse Invalid(IReadOnlyList<OrderValidationError> errors) => new(false, [], 0m, errors);
}

/// <summary>Línea calculada: precio unitario vigente y subtotal (cantidad × precio).</summary>
public sealed record ProcessedOrderLine(int ProductId, string ProductName, int Quantity, decimal UnitPrice, decimal Subtotal);

/// <summary>Error funcional con un código estable (para la lógica) y un mensaje legible (para el usuario).</summary>
public sealed record OrderValidationError(string Code, string Message, int? ProductId = null);
