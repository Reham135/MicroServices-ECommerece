using Common.Exceptions;
using EventBus.Abstractions;
using EventBus.Events;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.DTOs;
using OrderService.Models;

namespace OrderService.Services;

public class OrderServiceImpl : IOrderService
{
    private readonly OrderDbContext _context;
    private readonly IEventBus _eventBus;
    private readonly ILogger<OrderServiceImpl> _logger;

    public OrderServiceImpl(
        OrderDbContext context,
        IEventBus eventBus,
        ILogger<OrderServiceImpl> logger)
    {
        _context = context;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task<OrderResponse> CreateAsync(Guid userId, CreateOrderRequest request, string correlationId)
    {
        var order = new Order
        {
            UserId = userId,
            ShippingAddress = request.ShippingAddress,
            Notes = request.Notes,
            Status = OrderStatus.Pending,
            Items = request.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };

        order.TotalAmount = order.Items.Sum(i => i.TotalPrice);

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Order created: {OrderId} for user {UserId}, Total: {TotalAmount}",
            order.Id, userId, order.TotalAmount);

        // Publish OrderCreatedEvent for Payment Service to process
        var orderCreatedEvent = new OrderCreatedEvent
        {
            OrderId = order.Id,
            UserId = userId,
            TotalAmount = order.TotalAmount,
            CorrelationId = correlationId,
            Items = order.Items.Select(i => new OrderItemEvent
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };

        _eventBus.Publish(orderCreatedEvent);
        _logger.LogInformation("OrderCreatedEvent published for order {OrderId}", order.Id);

        // Update status to PaymentProcessing
        order.Status = OrderStatus.PaymentProcessing;
        await _context.SaveChangesAsync();

        return MapToResponse(order);
    }

    public async Task<OrderResponse?> GetByIdAsync(Guid id)
    {
        var order = await _context.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        return order == null ? null : MapToResponse(order);
    }

    public async Task<OrderListResponse> GetByUserIdAsync(Guid userId, int page = 1, int pageSize = 10)
    {
        var query = _context.Orders
            .Include(o => o.Items)
            .Where(o => o.UserId == userId);

        var totalCount = await query.CountAsync();

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new OrderListResponse(
            orders.Select(MapToResponse).ToList(),
            totalCount,
            page,
            pageSize
        );
    }

    public async Task<OrderListResponse> GetAllAsync(int page = 1, int pageSize = 10, OrderStatus? status = null)
    {
        var query = _context.Orders.Include(o => o.Items).AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        var totalCount = await query.CountAsync();

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new OrderListResponse(
            orders.Select(MapToResponse).ToList(),
            totalCount,
            page,
            pageSize
        );
    }

    public async Task<bool> UpdateStatusAsync(Guid orderId, OrderStatus status)
    {
        var order = await _context.Orders.FindAsync(orderId);
        if (order == null) return false;

        order.Status = status;
        order.UpdatedAt = DateTime.UtcNow;

        if (status == OrderStatus.Paid)
            order.PaidAt = DateTime.UtcNow;
        else if (status == OrderStatus.Shipped)
            order.ShippedAt = DateTime.UtcNow;
        else if (status == OrderStatus.Delivered)
            order.DeliveredAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Order {OrderId} status updated to {Status}", orderId, status);

        return true;
    }

    public async Task<bool> CancelAsync(Guid orderId, Guid userId)
    {
        var order = await _context.Orders.FindAsync(orderId);
        if (order == null) return false;

        if (order.UserId != userId)
        {
            throw new ValidationException("You can only cancel your own orders");
        }

        if (order.Status != OrderStatus.Pending && order.Status != OrderStatus.PaymentProcessing)
        {
            throw new ValidationException("Order cannot be cancelled in its current status");
        }

        order.Status = OrderStatus.Cancelled;
        order.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Order {OrderId} cancelled by user {UserId}", orderId, userId);

        return true;
    }

    private static OrderResponse MapToResponse(Order order)
    {
        return new OrderResponse(
            order.Id,
            order.UserId,
            order.Status,
            order.Status.ToString(),
            order.TotalAmount,
            order.ShippingAddress,
            order.Notes,
            order.Items.Select(i => new OrderItemResponse(
                i.Id,
                i.ProductId,
                i.ProductName,
                i.Quantity,
                i.UnitPrice,
                i.TotalPrice
            )).ToList(),
            order.CreatedAt,
            order.PaidAt,
            order.ShippedAt,
            order.DeliveredAt
        );
    }
}
