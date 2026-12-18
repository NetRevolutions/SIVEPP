using Jarasoft.Application.Common.Models;
using Jarasoft.Application.Orders;
using Jarasoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Jarasoft.Infrastructure.Persistence.Repositories;

public sealed class OrderRepository(AppDbContext context) : IOrderRepository
{
    public Task<Order?> GetWithItemsAsync(int id, CancellationToken cancellationToken = default)
        => context.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public async Task<PagedResult<OrderSummaryDto>> SearchAsync(OrderFilter filter, CancellationToken cancellationToken = default)
    {
        var query = context.Orders.AsNoTracking();

        if (filter.FromDate is { } from)
        {
            query = query.Where(o => o.OrderDate >= from);
        }

        if (filter.ToDate is { } to)
        {
            query = query.Where(o => o.OrderDate <= to);
        }

        if (filter.Status is { } status)
        {
            query = query.Where(o => o.Status == status);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(o => o.OrderDate)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(o => new OrderSummaryDto(o.Id, o.OrderDate, o.Status, o.Total, o.Items.Count, o.CreatedBy))
            .ToListAsync(cancellationToken);

        return new PagedResult<OrderSummaryDto>(items, filter.Page, filter.PageSize, total);
    }

    public void Add(Order order) => context.Orders.Add(order);
}
