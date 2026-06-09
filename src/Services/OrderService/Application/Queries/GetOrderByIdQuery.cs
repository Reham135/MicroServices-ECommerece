using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderService.Application.DTOs;
using OrderService.Infrastructure;

namespace OrderService.Application.Queries;

/// <summary>
/// Query to get an order by ID
/// </summary>
public record GetOrderByIdQuery(Guid OrderId) : IRequest<OrderDto?>;

/// <summary>
/// Handler for GetOrderByIdQuery
/// </summary>
public class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderDto?>
{
    private readonly OrderDbContext _context;

    public GetOrderByIdQueryHandler(OrderDbContext context)
    {
        _context = context;
    }

    public async Task<OrderDto?> Handle(GetOrderByIdQuery query, CancellationToken cancellationToken)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == query.OrderId, cancellationToken);

        return order == null ? null : OrderDto.FromDomain(order);
    }
}
