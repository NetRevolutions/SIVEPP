using Jarasoft.Domain.Common;
using Jarasoft.Domain.Entities;
using Jarasoft.Domain.Enums;

namespace Jarasoft.UnitTests.Domain;

public class OrderTests
{
    private static readonly DateTime Now = new(2026, 12, 17, 15, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_WithoutItems_Throws()
    {
        var ex = Assert.Throws<DomainException>(() => new Order(Now, [], 0m));

        Assert.Equal("No se puede registrar una orden sin ítems.", ex.Message);
    }

    [Fact]
    public void Create_WithTotalDifferentFromSubtotals_Throws()
    {
        var items = new[] { new OrderItem(1, "Café", 2, 38.90m, 77.80m) };

        Assert.Throws<DomainException>(() => new Order(Now, items, 1.00m));
    }

    [Fact]
    public void Create_WithConsistentItems_IsRegistered()
    {
        var items = new[]
        {
            new OrderItem(1, "Café", 2, 38.90m, 77.80m),
            new OrderItem(2, "Quinua", 3, 18.50m, 55.50m)
        };

        var order = new Order(Now, items, 133.30m);

        Assert.Equal(OrderStatus.Registered, order.Status);
        Assert.Equal(133.30m, order.Total);
        Assert.Equal(2, order.Items.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void OrderItem_WithNonPositiveQuantity_Throws(int quantity)
    {
        Assert.Throws<DomainException>(() => new OrderItem(1, "Café", quantity, 10m, 10m));
    }
}
