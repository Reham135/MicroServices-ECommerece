using OrderService.DTOs;
using OrderService.Models;

namespace OrderService.Services;

public interface IOrderService
{
    Task<OrderResponse> CreateAsync(Guid userId, CreateOrderRequest request, string correlationId);
    Task<OrderResponse?> GetByIdAsync(Guid id);
    Task<OrderListResponse> GetByUserIdAsync(Guid userId, int page = 1, int pageSize = 10);
    Task<OrderListResponse> GetAllAsync(int page = 1, int pageSize = 10, OrderStatus? status = null);
    Task<bool> UpdateStatusAsync(Guid orderId, OrderStatus status);
    Task<bool> CancelAsync(Guid orderId, Guid userId);
}
