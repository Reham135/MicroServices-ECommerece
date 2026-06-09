using MediatR;
using OrderService.Domain.Events;

namespace OrderService.Application.EventHandlers;

/// <summary>
/// Handles OrderCreatedDomainEvent - for in-process side effects
/// </summary>
public class OrderCreatedDomainEventHandler : INotificationHandler<OrderCreatedDomainEvent>
{
    private readonly ILogger<OrderCreatedDomainEventHandler> _logger;

    public OrderCreatedDomainEventHandler(ILogger<OrderCreatedDomainEventHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(OrderCreatedDomainEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "[Domain Event] Order {OrderId} created for user {UserId}, Total: {TotalAmount}",
            notification.OrderId,
            notification.UserId,
            notification.TotalAmount);

        return Task.CompletedTask;
    }
}

/// <summary>
/// Handles OrderStatusChangedDomainEvent
/// </summary>
public class OrderStatusChangedDomainEventHandler : INotificationHandler<OrderStatusChangedDomainEvent>
{
    private readonly ILogger<OrderStatusChangedDomainEventHandler> _logger;

    public OrderStatusChangedDomainEventHandler(ILogger<OrderStatusChangedDomainEventHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(OrderStatusChangedDomainEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "[Domain Event] Order {OrderId} status changed from {PreviousStatus} to {NewStatus}",
            notification.OrderId,
            notification.PreviousStatus,
            notification.NewStatus);

        return Task.CompletedTask;
    }
}

/// <summary>
/// Handles OrderCancelledDomainEvent
/// </summary>
public class OrderCancelledDomainEventHandler : INotificationHandler<OrderCancelledDomainEvent>
{
    private readonly ILogger<OrderCancelledDomainEventHandler> _logger;

    public OrderCancelledDomainEventHandler(ILogger<OrderCancelledDomainEventHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(OrderCancelledDomainEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "[Domain Event] Order {OrderId} cancelled by user {UserId}, Previous status: {PreviousStatus}",
            notification.OrderId,
            notification.UserId,
            notification.PreviousStatus);

        return Task.CompletedTask;
    }
}
