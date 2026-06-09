using PaymentService.Models;

namespace PaymentService.DTOs;

public record PaymentResponse(
    Guid Id,
    Guid OrderId,
    Guid UserId,
    decimal Amount,
    PaymentStatus Status,
    string StatusText,
    PaymentMethod Method,
    string MethodText,
    string? TransactionId,
    string? FailureReason,
    DateTime CreatedAt,
    DateTime? ProcessedAt
);

public record PaymentListResponse(
    List<PaymentResponse> Payments,
    int TotalCount,
    int Page,
    int PageSize
);
