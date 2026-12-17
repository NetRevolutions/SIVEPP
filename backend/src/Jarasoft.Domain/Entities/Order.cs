using Jarasoft.Domain.Common;
using Jarasoft.Domain.Enums;

namespace Jarasoft.Domain.Entities;

public class Order : AuditableEntity
{
    private readonly List<OrderItem> _items = [];

    private Order() { } // EF Core

    /// <summary>
    /// Crea una orden con los importes ya calculados por el servicio interno.
    /// El dominio protege sus invariantes: al menos un ítem y total consistente con los subtotales.
    /// </summary>
    public Order(DateTime orderDate, IReadOnlyCollection<OrderItem> items, decimal total)
    {
        if (items is null || items.Count == 0)
        {
            throw new DomainException("No se puede registrar una orden sin ítems.");
        }

        if (items.Sum(i => i.Subtotal) != total)
        {
            throw new DomainException("El total de la orden no coincide con la suma de los subtotales.");
        }

        OrderDate = orderDate;
        Status = OrderStatus.Registered;
        Total = total;
        _items.AddRange(items);
    }

    public DateTime OrderDate { get; private set; }
    public OrderStatus Status { get; private set; }
    public decimal Total { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
}
