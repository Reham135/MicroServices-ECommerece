using Common.DDD;
using OrderService.Domain.Events;
using OrderService.Domain.Exceptions;

namespace OrderService.Domain.Aggregates;

/// <summary>
/// Order Aggregate Root - Contains all business logic for orders
/// </summary>
public class Order : AggregateRoot
{
    public Guid UserId { get; private set; }
    public OrderStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string? ShippingAddress { get; private set; }
    public string? Notes { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public DateTime? ShippedAt { get; private set; }
    public DateTime? DeliveredAt { get; private set; }

    private readonly List<OrderItem> _items = new();
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    // Required by EF Core
    private Order() { }

    /// <summary>
    /// Factory method - the only way to create an Order
    /// </summary>
    public static Order Create(
        Guid userId,
        string? shippingAddress,
        string? notes,
        List<(Guid productId, string productName, int quantity, decimal unitPrice)> items)
    {
        if (userId == Guid.Empty)
            throw new OrderDomainException("UserId cannot be empty");

        if (items == null || items.Count == 0)
            throw new OrderDomainException("Order must have at least one item");

        var order = new Order
        {
            UserId = userId,
            Status = OrderStatus.Pending,
            ShippingAddress = shippingAddress,
            Notes = notes
        };

        foreach (var item in items)
        {
            order.AddItem(item.productId, item.productName, item.quantity, item.unitPrice);
        }

        order.RecalculateTotal();

        // Raise domain event
        order.AddDomainEvent(new OrderCreatedDomainEvent(
            order.Id,
            order.UserId,
            order.TotalAmount));

        return order;
    }

    private void AddItem(Guid productId, string productName, int quantity, decimal unitPrice)
    {
        if (quantity <= 0)
            throw new OrderDomainException("Quantity must be greater than zero");

        if (unitPrice < 0)
            throw new OrderDomainException("Unit price cannot be negative");

        var item = new OrderItem(Id, productId, productName, quantity, unitPrice);
        _items.Add(item);
    }

    private void RecalculateTotal()
    {
        TotalAmount = _items.Sum(i => i.TotalPrice);
    }

    public void MarkAsPaymentProcessing()
    {
        if (Status != OrderStatus.Pending)
            throw new OrderDomainException($"Cannot start payment for order in {Status} status");

        var previousStatus = Status;
        Status = OrderStatus.PaymentProcessing;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new OrderStatusChangedDomainEvent(Id, previousStatus, Status));
    }

    public void MarkAsPaid()
    {
        if (Status != OrderStatus.PaymentProcessing)
            throw new OrderDomainException($"Cannot mark as paid when status is {Status}");

        var previousStatus = Status;
        Status = OrderStatus.Paid;
        PaidAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new OrderStatusChangedDomainEvent(Id, previousStatus, Status));
    }

    public void MarkAsPaymentFailed()
    {
        if (Status != OrderStatus.PaymentProcessing)
            throw new OrderDomainException($"Cannot mark as failed when status is {Status}");

        var previousStatus = Status;
        Status = OrderStatus.PaymentFailed;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new OrderStatusChangedDomainEvent(Id, previousStatus, Status));
    }

    public void Ship()
    {
        if (Status != OrderStatus.Paid)
            throw new OrderDomainException("Order must be paid before shipping");

        var previousStatus = Status;
        Status = OrderStatus.Shipped;
        ShippedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new OrderStatusChangedDomainEvent(Id, previousStatus, Status));
    }

    public void Deliver()
    {
        if (Status != OrderStatus.Shipped)
            throw new OrderDomainException("Order must be shipped before delivery");

        var previousStatus = Status;
        Status = OrderStatus.Delivered;
        DeliveredAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new OrderStatusChangedDomainEvent(Id, previousStatus, Status));
    }

    public void Cancel(Guid requestingUserId)
    {
        if (UserId != requestingUserId)
            throw new OrderDomainException("You can only cancel your own orders");

        if (Status != OrderStatus.Pending && Status != OrderStatus.PaymentProcessing)
            throw new OrderDomainException($"Order cannot be cancelled in {Status} status");

        var previousStatus = Status;
        Status = OrderStatus.Cancelled;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new OrderCancelledDomainEvent(Id, UserId, previousStatus));
    }

    public void UpdateStatus(OrderStatus newStatus)
    {
        switch (newStatus)
        {
            case OrderStatus.Paid:
                MarkAsPaid();
                break;
            case OrderStatus.PaymentFailed:
                MarkAsPaymentFailed();
                break;
            case OrderStatus.Shipped:
                Ship();
                break;
            case OrderStatus.Delivered:
                Deliver();
                break;
            default:
                var previousStatus = Status;
                Status = newStatus;
                UpdatedAt = DateTime.UtcNow;
                AddDomainEvent(new OrderStatusChangedDomainEvent(Id, previousStatus, Status));
                break;
        }
    }
}

/// <summary>
/// Order Item - Part of Order aggregate
/// </summary>
public class OrderItem
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal TotalPrice => Quantity * UnitPrice;

    // Required by EF Core
    private OrderItem()
    {
        ProductName = string.Empty;
    }

    internal OrderItem(Guid orderId, Guid productId, string productName, int quantity, decimal unitPrice)
    {
        OrderId = orderId;
        ProductId = productId;
        ProductName = productName;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}

public enum OrderStatus
{
    Pending = 0,
    PaymentProcessing = 1,
    Paid = 2,
    PaymentFailed = 3,
    Shipped = 4,
    Delivered = 5,
    Cancelled = 6
}
