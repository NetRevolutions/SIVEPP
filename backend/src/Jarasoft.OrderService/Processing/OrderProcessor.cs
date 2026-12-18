using Jarasoft.Contracts.OrderProcessing;
using Jarasoft.OrderService.Catalog;

namespace Jarasoft.OrderService.Processing;

/// <summary>
/// Reglas de negocio del registro de órdenes: valida estructura, cantidades, existencia,
/// estado y stock de los productos, y calcula subtotales y total con los precios vigentes.
/// </summary>
public sealed class OrderProcessor(IProductCatalogReader catalog, ILogger<OrderProcessor> logger)
{
    public const int MaxItemsPerOrder = 50;

    public async Task<ProcessOrderResponse> ProcessAsync(ProcessOrderRequest request, CancellationToken cancellationToken)
    {
        var items = request.Items ?? [];

        // 1) Validaciones estructurales: no requieren consultar la base de datos.
        var structuralErrors = ValidateStructure(items);
        if (structuralErrors.Count > 0)
        {
            return Reject(structuralErrors);
        }

        // 2) Validaciones contra el catálogo vigente.
        var products = await catalog.GetByIdsAsync(items.Select(i => i.ProductId).ToList(), cancellationToken);
        var errors = new List<OrderValidationError>();
        var lines = new List<ProcessedOrderLine>(items.Count);

        foreach (var item in items)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
            {
                errors.Add(new(OrderValidationCodes.ProductNotFound,
                    $"El producto con id {item.ProductId} no existe.", item.ProductId));
                continue;
            }

            if (!product.IsActive)
            {
                errors.Add(new(OrderValidationCodes.ProductInactive,
                    $"El producto '{product.Name}' está inactivo y no puede venderse.", product.Id));
                continue;
            }

            if (item.Quantity > product.Stock)
            {
                errors.Add(new(OrderValidationCodes.InsufficientStock,
                    $"Stock insuficiente para '{product.Name}'. Disponible: {product.Stock}, solicitado: {item.Quantity}.", product.Id));
                continue;
            }

            lines.Add(new ProcessedOrderLine(product.Id, product.Name, item.Quantity, product.Price,
                CalculateSubtotal(product.Price, item.Quantity)));
        }

        if (errors.Count > 0)
        {
            return Reject(errors);
        }

        var total = lines.Sum(l => l.Subtotal);
        logger.LogInformation("Orden procesada: {Lines} líneas, total {Total}", lines.Count, total);
        return new ProcessOrderResponse(true, lines, total, []);
    }

    public static decimal CalculateSubtotal(decimal unitPrice, int quantity)
        => decimal.Round(unitPrice * quantity, 2, MidpointRounding.AwayFromZero);

    private static List<OrderValidationError> ValidateStructure(IReadOnlyList<ProcessOrderItem> items)
    {
        var errors = new List<OrderValidationError>();

        if (items.Count == 0)
        {
            errors.Add(new(OrderValidationCodes.EmptyOrder, "No se puede registrar una orden sin ítems."));
            return errors;
        }

        if (items.Count > MaxItemsPerOrder)
        {
            errors.Add(new(OrderValidationCodes.TooManyItems, $"Una orden admite como máximo {MaxItemsPerOrder} ítems."));
        }

        errors.AddRange(items
            .Where(i => i.Quantity <= 0)
            .Select(i => new OrderValidationError(OrderValidationCodes.InvalidQuantity,
                $"La cantidad del producto {i.ProductId} debe ser mayor a cero.", i.ProductId)));

        errors.AddRange(items
            .GroupBy(i => i.ProductId)
            .Where(g => g.Count() > 1)
            .Select(g => new OrderValidationError(OrderValidationCodes.DuplicateProduct,
                $"El producto {g.Key} aparece más de una vez; agrupa las cantidades en un solo ítem.", g.Key)));

        return errors;
    }

    private ProcessOrderResponse Reject(IReadOnlyList<OrderValidationError> errors)
    {
        logger.LogInformation("Orden rechazada: {Codes}", errors.Select(e => e.Code).Distinct());
        return ProcessOrderResponse.Invalid(errors);
    }
}
