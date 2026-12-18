using Jarasoft.Application.Common.Interfaces;
using Jarasoft.Application.Orders;
using Jarasoft.Application.Products;
using Jarasoft.Contracts.OrderProcessing;
using Jarasoft.Domain.Entities;
using NSubstitute;

namespace Jarasoft.UnitTests.Application;

/// <summary>Orquestación del registro de órdenes en la API principal.</summary>
public class OrderAppServiceTests
{
    private readonly IOrderProcessingClient _processingClient = Substitute.For<IOrderProcessingClient>();
    private readonly IOrderRepository _orders = Substitute.For<IOrderRepository>();
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private OrderAppService CreateSut() => new(
        _processingClient, _orders, _products, _unitOfWork, TimeProvider.System,
        new CreateOrderRequestValidator(), new OrderFilterValidator());

    private static Product ProductWithId(int id, int stock)
    {
        var product = new Product($"Producto {id}", null, 10m, stock, categoryId: 1);
        typeof(Product).BaseType!.GetProperty(nameof(Product.Id))!.SetValue(product, id);
        return product;
    }

    [Fact]
    public async Task Create_WhenInternalServiceRejects_ThrowsWithErrorsAndPersistsNothing()
    {
        var errors = new[] { new OrderValidationError(OrderValidationCodes.InsufficientStock, "Stock insuficiente", 1) };
        _processingClient.ProcessAsync(Arg.Any<ProcessOrderRequest>(), Arg.Any<CancellationToken>())
            .Returns(ProcessOrderResponse.Invalid(errors));

        var ex = await Assert.ThrowsAsync<OrderRejectedException>(
            () => CreateSut().CreateAsync(new CreateOrderRequest([new(1, 5)])));

        Assert.Equal(OrderValidationCodes.InsufficientStock, Assert.Single(ex.Errors).Code);
        _orders.DidNotReceive().Add(Arg.Any<Order>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_WhenValid_UsesServiceAmountsDecreasesStockAndSaves()
    {
        var product = ProductWithId(1, stock: 10);
        _processingClient.ProcessAsync(Arg.Any<ProcessOrderRequest>(), Arg.Any<CancellationToken>())
            .Returns(new ProcessOrderResponse(true, [new ProcessedOrderLine(1, "Producto 1", 3, 10m, 30m)], 30m, []));
        _products.GetByIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns([product]);

        var result = await CreateSut().CreateAsync(new CreateOrderRequest([new(1, 3)]));

        Assert.Equal(30m, result.Total);
        Assert.Equal(7, product.Stock);
        _orders.Received(1).Add(Arg.Is<Order>(o => o.Total == 30m && o.Items.Count == 1));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _processingClient.Received(1).ProcessAsync(
            Arg.Is<ProcessOrderRequest>(r => r.Items.Single().ProductId == 1 && r.Items.Single().Quantity == 3),
            Arg.Any<CancellationToken>());
    }
}
