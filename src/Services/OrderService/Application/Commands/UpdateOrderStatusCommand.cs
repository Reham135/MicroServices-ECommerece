using Common.Exceptions;
using MediatR;
using OrderService.Domain.Aggregates;
using OrderService.Infrastructure;

namespace OrderService.Application.Commands;

/// <summary>
/// Command to update order status (admin only)
/// </summary>
public record UpdateOrderStatusCommand(Guid OrderId, OrderStatus NewStatus) : IRequest<bool>;

/// <summary>
/// Handler for UpdateOrderStatusCommand
/// </summary>
public class UpdateOrderStatusCommandHandler : IRequestHandler<UpdateOrderStatusCommand, bool>
{
    private readonly OrderDbContext _context;
    private readonly IMediator _mediator;
    private readonly ILogger<UpdateOrderStatusCommandHandler> _logger;

    public UpdateOrderStatusCommandHandler(
        OrderDbContext context,
        IMediator mediator,
        ILogger<UpdateOrderStatusCommandHandler> logger)
    {
        _context = context;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<bool> Handle(UpdateOrderStatusCommand command, CancellationToken cancellationToken)
    {
        var order = await _context.Orders.FindAsync(new object[] { command.OrderId }, cancellationToken);

        if (order == null)
            throw new NotFoundException("Order", command.OrderId);

        order.UpdateStatus(command.NewStatus);
        await _context.SaveChangesAsync(cancellationToken);

        // Dispatch domain events
        foreach (var domainEvent in order.DomainEvents)
        {
            await _mediator.Publish(domainEvent, cancellationToken);
        }
        order.ClearDomainEvents();

        _logger.LogInformation("Order {OrderId} status updated to {Status}",
            command.OrderId, command.NewStatus);

        return true;
    }
}
