using Jarasoft.Domain.Common;
using Jarasoft.Domain.Entities;

namespace Jarasoft.UnitTests.Domain;

public class ProductTests
{
    private static Product NewProduct(int stock = 10) => new("Quinua blanca 1 kg", null, 18.50m, stock, categoryId: 1);

    [Fact]
    public void DecreaseStock_WithEnoughStock_ReducesStock()
    {
        var product = NewProduct(stock: 10);

        product.DecreaseStock(4);

        Assert.Equal(6, product.Stock);
    }

    [Fact]
    public void DecreaseStock_ExactlyAvailableStock_LeavesZero()
    {
        var product = NewProduct(stock: 3);

        product.DecreaseStock(3);

        Assert.Equal(0, product.Stock);
    }

    [Fact]
    public void DecreaseStock_MoreThanAvailable_ThrowsAndKeepsStock()
    {
        var product = NewProduct(stock: 2);

        var ex = Assert.Throws<DomainException>(() => product.DecreaseStock(3));

        Assert.Contains("Stock insuficiente", ex.Message);
        Assert.Equal(2, product.Stock);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void DecreaseStock_NonPositiveQuantity_Throws(int quantity)
    {
        Assert.Throws<DomainException>(() => NewProduct().DecreaseStock(quantity));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithNonPositivePrice_Throws(decimal price)
    {
        Assert.Throws<DomainException>(() => new Product("Café", null, price, 1, 1));
    }
}
