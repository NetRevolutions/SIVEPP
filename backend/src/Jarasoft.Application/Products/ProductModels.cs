using Jarasoft.Application.Common.Models;

namespace Jarasoft.Application.Products;

public sealed record ProductDto(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int Stock,
    int CategoryId,
    string CategoryName,
    bool IsActive,
    DateTime CreatedAt,
    string CreatedBy,
    DateTime? UpdatedAt,
    string? UpdatedBy,
    string Version);

public record SaveProductRequest(string Name, string? Description, decimal Price, int Stock, int CategoryId);

/// <summary>
/// Edición de un producto. <paramref name="Version"/> es la versión que el usuario tenía en pantalla
/// (<see cref="ProductDto.Version"/>): si ya no es la vigente, la edición se rechaza con 409.
/// </summary>
public sealed record UpdateProductRequest(
    string Name, string? Description, decimal Price, int Stock, int CategoryId, string? Version)
    : SaveProductRequest(Name, Description, Price, Stock, CategoryId);

/// <summary>Filtros de búsqueda de productos.</summary>
public sealed record ProductFilter : PagedQuery
{
    /// <summary>Texto contenido en el nombre del producto.</summary>
    public string? Search { get; init; }
    public int? CategoryId { get; init; }
    /// <summary>true = solo activos, false = solo inactivos, null = todos.</summary>
    public bool? IsActive { get; init; }
}
