using Jarasoft.Application.Common.Models;
using Jarasoft.Domain.Entities;

namespace Jarasoft.Application.Orders;

public interface IOrderRepository
{
    Task<Order?> GetWithItemsAsync(int id, CancellationToken cancellationToken = default);
    Task<PagedResult<OrderSummaryDto>> SearchAsync(OrderFilter filter, CancellationToken cancellationToken = default);
    void Add(Order order);
}
