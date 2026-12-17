using Jarasoft.Domain.Common;

namespace Jarasoft.Domain.Entities;

public class Category : AuditableEntity
{
    public const int NameMaxLength = 100;

    private readonly List<Product> _products = [];

    private Category() { } // EF Core

    public Category(string name)
    {
        SetName(name);
        IsActive = true;
    }

    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public IReadOnlyCollection<Product> Products => _products.AsReadOnly();

    public void Rename(string name) => SetName(name);

    public void Activate() => IsActive = true;

    /// <summary>
    /// Regla: no se puede desactivar una categoría con productos activos asociados.
    /// El llamador indica si existen productos activos (consultado en persistencia).
    /// </summary>
    public void Deactivate(bool hasActiveProducts)
    {
        if (hasActiveProducts)
        {
            throw new DomainException(
                $"No se puede desactivar la categoría '{Name}' porque tiene productos activos asociados.");
        }

        IsActive = false;
    }

    private void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("El nombre de la categoría es obligatorio.");
        }

        name = name.Trim();
        if (name.Length > NameMaxLength)
        {
            throw new DomainException($"El nombre de la categoría no puede superar {NameMaxLength} caracteres.");
        }

        Name = name;
    }
}
