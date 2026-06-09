using Common.Exceptions;
using MediatR;
using OrderService.Domain.Exceptions;
using OrderService.Infrastructure;

namespace OrderService.Application.Commands;

/// <summary>
/// Command to cancel an order
/// </summary>
public record CancelOrderCommand(Guid OrderId, Guid UserId) : IRequest<bool>;

/// <summary>
/// Handler for CancelOrderCommand
/// </summary>
public class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand, bool>
{
    private readonly OrderDbContext _context;
    private readonly IMediator _mediator;
    private readonly ILogger<CancelOrderCommandHandler> _logger;

    public CancelOrderCommandHandler(
        OrderDbContext context,
        IMediator mediator,
        ILogger<CancelOrderCommandHandler> logger)
    {
        _context = context;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<bool> Handle(CancelOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await _context.Orders.FindAsync(new object[] { command.OrderId }, cancellationToken);

        if (order == null)
            throw new NotFoundException("Order", command.OrderId);

        try
        {
            order.Cancel(command.UserId);
        }
        catch (OrderDomainException ex)
        {
            throw new ValidationException(ex.Message);
        }

        await _context.SaveChangesAsync(cancellationToken);

        // Dispatch domain events
        foreach (var domainEvent in order.DomainEvents)
        {
            await _mediator.Publish(domainEvent, cancellationToken);
        }
        order.ClearDomainEvents();

        _logger.LogInformation("Order {OrderId} cancelled by user {UserId}",
            command.OrderId, command.UserId);

        return true;
    }
}
