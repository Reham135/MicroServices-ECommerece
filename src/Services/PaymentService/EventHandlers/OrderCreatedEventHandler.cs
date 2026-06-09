using EventBus.Abstractions;
using EventBus.Events;
using PaymentService.Services;

namespace PaymentService.EventHandlers;

public class OrderCreatedEventHandler : IIntegrationEventHandler<OrderCreatedEvent>
{
    private readonly IPaymentService _paymentService;
    private readonly ILogger<OrderCreatedEventHandler> _logger;

    public OrderCreatedEventHandler(
        IPaymentService paymentService,
        ILogger<OrderCreatedEventHandler> logger)
    {
        _paymentService = paymentService;
        _logger = logger;
    }

    public async Task HandleAsync(OrderCreatedEvent @event)
    {
        _logger.LogInformation(
            "Handling OrderCreatedEvent for Order {OrderId}, User {UserId}, Amount: {Amount}",
            @event.OrderId, @event.UserId, @event.TotalAmount);

        try
        {
            await _paymentService.ProcessPaymentAsync(
                @event.OrderId,
                @event.UserId,
                @event.TotalAmount,
                @event.CorrelationId);

            _logger.LogInformation(
                "Payment processing completed for Order {OrderId}",
                @event.OrderId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing payment for Order {OrderId}",
                @event.OrderId);
            throw;
        }
    }
}
