using Jarasoft.Domain.Common;

namespace Jarasoft.Domain.Entities;

/// <summary>
/// Detalle de orden. Guarda una "foto" del nombre y precio del producto al momento de la venta,
/// para que el historial no cambie si luego se modifica el producto.
/// </summary>
public class OrderItem
{
    private OrderItem() { } // EF Core

    public OrderItem(int productId, string productName, int quantity, decimal unitPrice, decimal subtotal)
    {
        if (productId <= 0)
        {
            throw new DomainException("El producto del ítem es obligatorio.");
        }

        if (quantity <= 0)
        {
            throw new DomainException("La cantidad de cada ítem debe ser mayor a cero.");
        }

        if (unitPrice <= 0 || subtotal <= 0)
        {
            throw new DomainException("El precio unitario y el subtotal deben ser mayores a cero.");
        }

        ProductId = productId;
        ProductName = productName;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Subtotal = subtotal;
    }

    public int Id { get; private set; }
    public int OrderId { get; private set; }
    public int ProductId { get; private set; }
    public Product? Product { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Subtotal { get; private set; }
}
