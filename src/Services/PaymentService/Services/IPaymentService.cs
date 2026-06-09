using PaymentService.DTOs;
using PaymentService.Models;

namespace PaymentService.Services;

public interface IPaymentService
{
    Task<PaymentResponse> ProcessPaymentAsync(Guid orderId, Guid userId, decimal amount, string correlationId);
    Task<PaymentResponse?> GetByIdAsync(Guid id);
    Task<PaymentResponse?> GetByOrderIdAsync(Guid orderId);
    Task<PaymentListResponse> GetByUserIdAsync(Guid userId, int page = 1, int pageSize = 10);
    Task<PaymentListResponse> GetAllAsync(int page = 1, int pageSize = 10, PaymentStatus? status = null);
}
