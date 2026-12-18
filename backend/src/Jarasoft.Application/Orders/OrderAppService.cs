using FluentValidation;
using Jarasoft.Application.Common.Exceptions;
using Jarasoft.Application.Common.Interfaces;
using Jarasoft.Application.Common.Models;
using Jarasoft.Application.Products;
using Jarasoft.Contracts.OrderProcessing;
using Jarasoft.Domain.Entities;

namespace Jarasoft.Application.Orders;

/// <summary>
/// Orquesta el registro de órdenes:
/// 1) delega validación y cálculo al servicio interno,
/// 2) descuenta stock y persiste la orden en una sola transacción.
/// </summary>
public sealed class OrderAppService(
    IOrderProcessingClient processingClient,
    IOrderRepository orders,
    IProductRepository products,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    IValidator<CreateOrderRequest> createValidator,
    IValidator<OrderFilter> filterValidator) : IOrderAppService
{
    public async Task<OrderDetailDto> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var processing = await processingClient.ProcessAsync(
            new ProcessOrderRequest(request.Items.Select(i => new ProcessOrderItem(i.ProductId, i.Quantity)).ToList()),
            cancellationToken);

        if (!processing.IsValid)
        {
            throw new OrderRejectedException(processing.Errors);
        }

        // Descuento de stock con concurrencia optimista: si otro usuario vendió el mismo producto
        // entre la validación y el guardado, el dominio o el rowversion lo detectan.
        var trackedProducts = await products.GetByIdsAsync(processing.Lines.Select(l => l.ProductId).ToList(), cancellationToken);
        foreach (var line in processing.Lines)
        {
            var product = trackedProducts.FirstOrDefault(p => p.Id == line.ProductId)
                ?? throw new ConflictException($"El producto {line.ProductId} ya no está disponible.");
            product.DecreaseStock(line.Quantity);
        }

        var order = new Order(
            timeProvider.GetUtcNow().UtcDateTime,
            processing.Lines.Select(l => new OrderItem(l.ProductId, l.ProductName, l.Quantity, l.UnitPrice, l.Subtotal)).ToList(),
            processing.Total);

        orders.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToDetail(order);
    }

    public async Task<OrderDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetWithItemsAsync(id, cancellationToken) ?? throw new NotFoundException("La orden", id);
        return ToDetail(order);
    }

    public async Task<PagedResult<OrderSummaryDto>> SearchAsync(OrderFilter filter, CancellationToken cancellationToken = default)
    {
        await filterValidator.ValidateAndThrowAsync(filter, cancellationToken);
        return await orders.SearchAsync(filter, cancellationToken);
    }

    private static OrderDetailDto ToDetail(Order o) => new(
        o.Id, o.OrderDate, o.Status, o.Total, o.CreatedBy,
        o.Items.Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.Subtotal)).ToList());
}
