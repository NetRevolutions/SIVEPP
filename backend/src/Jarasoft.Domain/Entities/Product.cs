using Jarasoft.Domain.Common;

namespace Jarasoft.Domain.Entities;

public class Product : AuditableEntity
{
    public const int NameMaxLength = 150;
    public const int DescriptionMaxLength = 500;

    private Product() { } // EF Core

    public Product(string name, string? description, decimal price, int stock, int categoryId)
    {
        Update(name, description, price, stock, categoryId);
        IsActive = true;
    }

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal Price { get; private set; }
    public int Stock { get; private set; }
    public int CategoryId { get; private set; }
    public Category? Category { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>Token de concurrencia optimista (rowversion) para proteger el stock.</summary>
    public byte[] RowVersion { get; private set; } = [];

    public void Update(string name, string? description, decimal price, int stock, int categoryId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("El nombre del producto es obligatorio.");
        }

        if (name.Trim().Length > NameMaxLength)
        {
            throw new DomainException($"El nombre del producto no puede superar {NameMaxLength} caracteres.");
        }

        if (description?.Length > DescriptionMaxLength)
        {
            throw new DomainException($"La descripción no puede superar {DescriptionMaxLength} caracteres.");
        }

        if (price <= 0)
        {
            throw new DomainException("El precio debe ser mayor a cero.");
        }

        if (stock < 0)
        {
            throw new DomainException("El stock no puede ser negativo.");
        }

        if (categoryId <= 0)
        {
            throw new DomainException("La categoría es obligatoria.");
        }

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Price = decimal.Round(price, 2);
        Stock = stock;
        CategoryId = categoryId;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    /// <summary>Descuenta stock al registrar una orden.</summary>
    public void DecreaseStock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("La cantidad a descontar debe ser mayor a cero.");
        }

        if (quantity > Stock)
        {
            throw new DomainException(
                $"Stock insuficiente para '{Name}'. Disponible: {Stock}, solicitado: {quantity}.");
        }

        Stock -= quantity;
    }
}
