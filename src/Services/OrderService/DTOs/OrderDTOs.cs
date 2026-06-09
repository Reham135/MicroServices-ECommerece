using System.ComponentModel.DataAnnotations;
using OrderService.Models;

namespace OrderService.DTOs;

public record CreateOrderRequest(
    [Required] List<OrderItemRequest> Items,
    string? ShippingAddress,
    string? Notes
);

public record OrderItemRequest(
    [Required] Guid ProductId,
    [Required] string ProductName,
    [Required][Range(1, int.MaxValue)] int Quantity,
    [Required][Range(0.01, double.MaxValue)] decimal UnitPrice
);

public record OrderResponse(
    Guid Id,
    Guid UserId,
    OrderStatus Status,
    string StatusText,
    decimal TotalAmount,
    string? ShippingAddress,
    string? Notes,
    List<OrderItemResponse> Items,
    DateTime CreatedAt,
    DateTime? PaidAt,
    DateTime? ShippedAt,
    DateTime? DeliveredAt
);

public record OrderItemResponse(
    Guid Id,
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice
);

public record OrderListResponse(
    List<OrderResponse> Orders,
    int TotalCount,
    int Page,
    int PageSize
);
