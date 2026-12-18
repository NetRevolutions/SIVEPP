using Jarasoft.Application.Common.Models;
using Jarasoft.Domain.Enums;

namespace Jarasoft.Application.Orders;

public sealed record CreateOrderRequest(IReadOnlyList<CreateOrderItemRequest> Items);

/// <summary>El cliente solo envía producto y cantidad: precios y total se calculan en backend.</summary>
public sealed record CreateOrderItemRequest(int ProductId, int Quantity);

public sealed record OrderSummaryDto(int Id, DateTime OrderDate, OrderStatus Status, decimal Total, int ItemsCount, string CreatedBy);

public sealed record OrderDetailDto(
    int Id,
    DateTime OrderDate,
    OrderStatus Status,
    decimal Total,
    string CreatedBy,
    IReadOnlyList<OrderItemDto> Items);

public sealed record OrderItemDto(int ProductId, string ProductName, int Quantity, decimal UnitPrice, decimal Subtotal);

/// <summary>Filtros del historial de órdenes. Las fechas son instantes UTC (el frontend convierte su día local).</summary>
public sealed record OrderFilter : PagedQuery
{
    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
    public OrderStatus? Status { get; init; }
}
