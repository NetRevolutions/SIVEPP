using Jarasoft.Contracts.OrderProcessing;
using Jarasoft.OrderService.Catalog;
using Jarasoft.OrderService.Processing;
using Microsoft.Extensions.Logging.Abstractions;

namespace Jarasoft.UnitTests.OrderService;

/// <summary>Reglas críticas del registro de órdenes, resueltas por el servicio interno.</summary>
public class OrderProcessorTests
{
    private static readonly ProductSnapshot Cafe = new(1, "Café de Chanchamayo", 38.90m, 120, true);
    private static readonly ProductSnapshot Quinua = new(2, "Quinua de Puno", 18.50m, 200, true);
    private static readonly ProductSnapshot SinStock = new(3, "Toritos de Pucará", 45.00m, 0, true);
    private static readonly ProductSnapshot Inactivo = new(4, "Mate burilado", 55.00m, 12, false);

    private readonly FakeCatalogReader _catalog = new(Cafe, Quinua, SinStock, Inactivo);

    private OrderProcessor CreateSut() => new(_catalog, NullLogger<OrderProcessor>.Instance);

    private static ProcessOrderRequest Request(params (int ProductId, int Quantity)[] items)
        => new(items.Select(i => new ProcessOrderItem(i.ProductId, i.Quantity)).ToList());

    [Fact]
    public async Task ValidOrder_CalculatesSubtotalsAndTotalWithCurrentPrices()
    {
        var result = await CreateSut().ProcessAsync(Request((1, 2), (2, 3)), default);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Collection(result.Lines,
            l => { Assert.Equal(38.90m, l.UnitPrice); Assert.Equal(77.80m, l.Subtotal); },
            l => { Assert.Equal(18.50m, l.UnitPrice); Assert.Equal(55.50m, l.Subtotal); });
        Assert.Equal(133.30m, result.Total);
    }

    [Fact]
    public async Task OrderWithoutItems_IsRejectedWithoutQueryingCatalog()
    {
        var result = await CreateSut().ProcessAsync(Request(), default);

        Assert.False(result.IsValid);
        Assert.Equal(OrderValidationCodes.EmptyOrder, Assert.Single(result.Errors).Code);
        Assert.Equal(0, _catalog.Calls);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task NonPositiveQuantity_IsRejected(int quantity)
    {
        var result = await CreateSut().ProcessAsync(Request((1, quantity)), default);

        Assert.False(result.IsValid);
        Assert.Equal(OrderValidationCodes.InvalidQuantity, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public async Task QuantityGreaterThanStock_IsRejectedWithAvailableStockInMessage()
    {
        var result = await CreateSut().ProcessAsync(Request((1, 121)), default);

        var error = Assert.Single(result.Errors);
        Assert.False(result.IsValid);
        Assert.Equal(OrderValidationCodes.InsufficientStock, error.Code);
        Assert.Contains("Disponible: 120", error.Message);
        Assert.Equal(0m, result.Total);
    }

    [Fact]
    public async Task QuantityEqualToStock_IsAccepted()
    {
        var result = await CreateSut().ProcessAsync(Request((1, 120)), default);

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task ProductWithoutStock_IsRejected()
    {
        var result = await CreateSut().ProcessAsync(Request((3, 1)), default);

        Assert.Equal(OrderValidationCodes.InsufficientStock, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public async Task InactiveOrUnknownProducts_ReportAllErrorsAtOnce()
    {
        var result = await CreateSut().ProcessAsync(Request((4, 1), (999, 1), (1, 1)), default);

        Assert.False(result.IsValid);
        Assert.Equal(
            [OrderValidationCodes.ProductInactive, OrderValidationCodes.ProductNotFound],
            result.Errors.Select(e => e.Code));
    }

    [Fact]
    public async Task DuplicatedProduct_IsRejected()
    {
        var result = await CreateSut().ProcessAsync(Request((1, 1), (1, 2)), default);

        Assert.Equal(OrderValidationCodes.DuplicateProduct, Assert.Single(result.Errors).Code);
    }

    [Theory]
    [InlineData(38.90, 3, 116.70)]
    [InlineData(0.10, 3, 0.30)]
    [InlineData(189.00, 1, 189.00)]
    public void CalculateSubtotal_IsExactWithTwoDecimals(decimal price, int quantity, decimal expected)
    {
        Assert.Equal(expected, OrderProcessor.CalculateSubtotal(price, quantity));
    }
}
