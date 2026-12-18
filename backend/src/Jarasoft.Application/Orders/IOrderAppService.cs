using Jarasoft.Application.Common.Models;

namespace Jarasoft.Application.Orders;

public interface IOrderAppService
{
    Task<OrderDetailDto> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PagedResult<OrderSummaryDto>> SearchAsync(OrderFilter filter, CancellationToken cancellationToken = default);
}
