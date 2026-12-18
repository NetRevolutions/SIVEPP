namespace Jarasoft.OrderService.Catalog;

/// <summary>Datos mínimos de un producto necesarios para validar y calcular una orden.</summary>
public sealed record ProductSnapshot(int Id, string Name, decimal Price, int Stock, bool IsActive);
