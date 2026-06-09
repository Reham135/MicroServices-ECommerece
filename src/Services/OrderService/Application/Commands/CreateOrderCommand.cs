using EventBus.Abstractions;
using EventBus.Events;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderService.Application.DTOs;
using OrderService.Domain.Aggregates;
using OrderService.Infrastructure;

namespace OrderService.Application.Commands;

/// <summary>
/// Command to create a new order
/// </summary>
public record CreateOrderCommand(
    Guid UserId,
    string? ShippingAddress,
    string? Notes,
    List<CreateOrderItemDto> Items,
    string CorrelationId) : IRequest<OrderDto>;

public record CreateOrderItemDto(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice);

/// <summary>
/// Handler for CreateOrderCommand
/// </summary>
public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, OrderDto>
{
    private readonly OrderDbContext _context;
    private readonly IEventBus _eventBus;
    private readonly IMediator _mediator;
    private readonly ILogger<CreateOrderCommandHandler> _logger;

    public CreateOrderCommandHandler(
        OrderDbContext context,
        IEventBus eventBus,
        IMediator mediator,
        ILogger<CreateOrderCommandHandler> logger)
    {
        _context = context;
        _eventBus = eventBus;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<OrderDto> Handle(CreateOrderCommand command, CancellationToken cancellationToken)
    {
        // 1. Create domain aggregate using factory method
        var items = command.Items
            .Select(i => (i.ProductId, i.ProductName, i.Quantity, i.UnitPrice))
            .ToList();

        var order = Order.Create(
            command.UserId,
            command.ShippingAddress,
            command.Notes,
            items);

        // 2. Persist the aggregate
        _context.Orders.Add(order);
        await _context.SaveChangesAsync(cancellationToken);

        // 3. Dispatch domain events via MediatR
        foreach (var domainEvent in order.DomainEvents)
        {
            await _mediator.Publish(domainEvent, cancellationToken);
        }
        order.ClearDomainEvents();

        _logger.LogInformation("Order created: {OrderId} for user {UserId}, Total: {TotalAmount}",
            order.Id, order.UserId, order.TotalAmount);

        // 4. Publish integration event for PaymentService
        var integrationEvent = new OrderCreatedEvent
        {
            OrderId = order.Id,
            UserId = order.UserId,
            TotalAmount = order.TotalAmount,
            CorrelationId = command.CorrelationId,
            Items = order.Items.Select(i => new OrderItemEvent
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };
        _eventBus.Publish(integrationEvent);

        // 5. Update status to PaymentProcessing
        order.MarkAsPaymentProcessing();
        await _context.SaveChangesAsync(cancellationToken);

        // Dispatch status change event
        foreach (var domainEvent in order.DomainEvents)
        {
            await _mediator.Publish(domainEvent, cancellationToken);
        }
        order.ClearDomainEvents();

        return OrderDto.FromDomain(order);
    }
}
