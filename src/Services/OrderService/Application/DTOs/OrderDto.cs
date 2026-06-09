using OrderService.Domain.Aggregates;

namespace OrderService.Application.DTOs;

/// <summary>
/// Data Transfer Object for Order
/// </summary>
public record OrderDto(
    Guid Id,
    Guid UserId,
    OrderStatus Status,
    string StatusText,
    decimal TotalAmount,
    string? ShippingAddress,
    string? Notes,
    List<OrderItemDto> Items,
    DateTime CreatedAt,
    DateTime? PaidAt,
    DateTime? ShippedAt,
    DateTime? DeliveredAt)
{
    public static OrderDto FromDomain(Order order)
    {
        return new OrderDto(
            order.Id,
            order.UserId,
            order.Status,
            order.Status.ToString(),
            order.TotalAmount,
            order.ShippingAddress,
            order.Notes,
            order.Items.Select(i => new OrderItemDto(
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

public record OrderItemDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice);

public record OrderListDto(
    List<OrderDto> Orders,
    int TotalCount,
    int Page,
    int PageSize);
