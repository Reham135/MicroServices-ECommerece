using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderService.Application.DTOs;
using OrderService.Infrastructure;

namespace OrderService.Application.Queries;

/// <summary>
/// Query to get orders for a specific user
/// </summary>
public record GetUserOrdersQuery(Guid UserId, int Page = 1, int PageSize = 10) : IRequest<OrderListDto>;

/// <summary>
/// Handler for GetUserOrdersQuery
/// </summary>
public class GetUserOrdersQueryHandler : IRequestHandler<GetUserOrdersQuery, OrderListDto>
{
    private readonly OrderDbContext _context;

    public GetUserOrdersQueryHandler(OrderDbContext context)
    {
        _context = context;
    }

    public async Task<OrderListDto> Handle(GetUserOrdersQuery query, CancellationToken cancellationToken)
    {
        var dbQuery = _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.UserId == query.UserId);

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
