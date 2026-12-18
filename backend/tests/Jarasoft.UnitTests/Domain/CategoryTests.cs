using Jarasoft.Domain.Common;
using Jarasoft.Domain.Entities;

namespace Jarasoft.UnitTests.Domain;

public class CategoryTests
{
    [Fact]
    public void Deactivate_WithActiveProducts_ThrowsAndStaysActive()
    {
        var category = new Category("Bebidas");

        var ex = Assert.Throws<DomainException>(() => category.Deactivate(hasActiveProducts: true));

        Assert.Contains("productos activos", ex.Message);
        Assert.True(category.IsActive);
    }

    [Fact]
    public void Deactivate_WithoutActiveProducts_Deactivates()
    {
        var category = new Category("Bebidas");

        category.Deactivate(hasActiveProducts: false);

        Assert.False(category.IsActive);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyName_Throws(string name)
    {
        Assert.Throws<DomainException>(() => new Category(name));
    }
}
