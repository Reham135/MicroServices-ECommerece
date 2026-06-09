using EventBus.Abstractions;
using EventBus.Events;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.DTOs;
using PaymentService.Models;

namespace PaymentService.Services;

public class PaymentServiceImpl : IPaymentService
{
    private readonly PaymentDbContext _context;
    private readonly IEventBus _eventBus;
    private readonly ILogger<PaymentServiceImpl> _logger;
    private readonly Random _random = new();

    public PaymentServiceImpl(
        PaymentDbContext context,
        IEventBus eventBus,
        ILogger<PaymentServiceImpl> logger)
    {
        _context = context;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task<PaymentResponse> ProcessPaymentAsync(Guid orderId, Guid userId, decimal amount, string correlationId)
    {
        _logger.LogInformation(
            "Processing payment for Order {OrderId}, Amount: {Amount}",
            orderId, amount);

        var payment = new Payment
        {
            OrderId = orderId,
            UserId = userId,
            Amount = amount,
            Status = PaymentStatus.Processing,
            Method = PaymentMethod.CreditCard
        };

        _context.Payments.Add(payment);
        await _context.SaveChangesAsync();

        // Simulate payment processing delay
        await Task.Delay(TimeSpan.FromSeconds(2));

        // Mock payment processing - 90% success rate
        var isSuccessful = _random.Next(100) < 90;

        if (isSuccessful)
        {
            payment.Status = PaymentStatus.Completed;
            payment.TransactionId = Guid.NewGuid().ToString("N")[..12].ToUpper();
            payment.ProcessedAt = DateTime.UtcNow;

            _logger.LogInformation(
                "Payment successful for Order {OrderId}, TransactionId: {TransactionId}",
                orderId, payment.TransactionId);
        }
        else
        {
            payment.Status = PaymentStatus.Failed;
            payment.FailureReason = "Payment declined by bank";
            payment.ProcessedAt = DateTime.UtcNow;

            _logger.LogWarning(
                "Payment failed for Order {OrderId}, Reason: {Reason}",
                orderId, payment.FailureReason);
        }

        payment.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Publish PaymentProcessedEvent
        var paymentEvent = new PaymentProcessedEvent
        {
            OrderId = orderId,
            PaymentId = payment.Id,
            IsSuccessful = isSuccessful,
            FailureReason = payment.FailureReason,
            ProcessedAt = payment.ProcessedAt ?? DateTime.UtcNow,
            CorrelationId = correlationId
        };

        _eventBus.Publish(paymentEvent);
        _logger.LogInformation(
            "PaymentProcessedEvent published for Order {OrderId}, Success: {IsSuccessful}",
            orderId, isSuccessful);

        return MapToResponse(payment);
    }

    public async Task<PaymentResponse?> GetByIdAsync(Guid id)
    {
        var payment = await _context.Payments.FindAsync(id);
        return payment == null ? null : MapToResponse(payment);
    }

    public async Task<PaymentResponse?> GetByOrderIdAsync(Guid orderId)
    {
        var payment = await _context.Payments
            .FirstOrDefaultAsync(p => p.OrderId == orderId);
        return payment == null ? null : MapToResponse(payment);
    }

    public async Task<PaymentListResponse> GetByUserIdAsync(Guid userId, int page = 1, int pageSize = 10)
    {
        var query = _context.Payments.Where(p => p.UserId == userId);

        var totalCount = await query.CountAsync();

        var payments = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => MapToResponse(p))
            .ToListAsync();

        return new PaymentListResponse(payments, totalCount, page, pageSize);
    }

    public async Task<PaymentListResponse> GetAllAsync(int page = 1, int pageSize = 10, PaymentStatus? status = null)
    {
        var query = _context.Payments.AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        var totalCount = await query.CountAsync();

        var payments = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => MapToResponse(p))
            .ToListAsync();

        return new PaymentListResponse(payments, totalCount, page, pageSize);
    }

    private static PaymentResponse MapToResponse(Payment payment)
    {
        return new PaymentResponse(
            payment.Id,
            payment.OrderId,
            payment.UserId,
            payment.Amount,
            payment.Status,
            payment.Status.ToString(),
            payment.Method,
            payment.Method.ToString(),
            payment.TransactionId,
            payment.FailureReason,
            payment.CreatedAt,
            payment.ProcessedAt
        );
    }
}
