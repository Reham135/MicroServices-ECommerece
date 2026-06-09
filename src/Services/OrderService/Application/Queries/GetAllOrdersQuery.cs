using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderService.Application.DTOs;
using OrderService.Domain.Aggregates;
using OrderService.Infrastructure;

namespace OrderService.Application.Queries;

/// <summary>
/// Query to get all orders (admin only)
/// </summary>
public record GetAllOrdersQuery(int Page = 1, int PageSize = 10, OrderStatus? Status = null) : IRequest<OrderListDto>;

/// <summary>
/// Handler for GetAllOrdersQuery
/// </summary>
public class GetAllOrdersQueryHandler : IRequestHandler<GetAllOrdersQuery, OrderListDto>
{
    private readonly OrderDbContext _context;

    public GetAllOrdersQueryHandler(OrderDbContext context)
    {
        _context = context;
    }

    public async Task<OrderListDto> Handle(GetAllOrdersQuery query, CancellationToken cancellationToken)
    {
        var dbQuery = _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .AsQueryable();

        if (query.Status.HasValue)
        {
            dbQuery = dbQuery.Where(o => o.Status == query.Status.Value);
        }

        var totalCount = await dbQuery.CountAsync(cancellationToken);

        var orders = await dbQuery
            .OrderByDescending(o => o.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new OrderListDto(
            orders.Select(OrderDto.FromDomain).ToList(),
            totalCount,
            query.Page,
            query.PageSize
        );
    }
}
