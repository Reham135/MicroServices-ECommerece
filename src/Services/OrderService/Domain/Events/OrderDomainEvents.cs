using Common.DDD;
using OrderService.Domain.Aggregates;

namespace OrderService.Domain.Events;

/// <summary>
/// Raised when a new order is created
/// </summary>
public record OrderCreatedDomainEvent(
    Guid OrderId,
    Guid UserId,
    decimal TotalAmount) : DomainEvent;

/// <summary>
/// Raised when order status changes
/// </summary>
public record OrderStatusChangedDomainEvent(
    Guid OrderId,
    OrderStatus PreviousStatus,
    OrderStatus NewStatus) : DomainEvent;

/// <summary>
/// Raised when an order is cancelled
/// </summary>
public record OrderCancelledDomainEvent(
    Guid OrderId,
    Guid UserId,
    OrderStatus PreviousStatus) : DomainEvent;
