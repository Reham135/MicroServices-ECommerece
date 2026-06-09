using EventBus.Abstractions;
using EventBus.Events;
using OrderService.Models;
using OrderService.Services;

namespace OrderService.EventHandlers;

public class PaymentProcessedEventHandler : IIntegrationEventHandler<PaymentProcessedEvent>
{
    private readonly IOrderService _orderService;
    private readonly ILogger<PaymentProcessedEventHandler> _logger;

    public PaymentProcessedEventHandler(
        IOrderService orderService,
        ILogger<PaymentProcessedEventHandler> logger)
    {
        _orderService = orderService;
        _logger = logger;
    }

    public async Task HandleAsync(PaymentProcessedEvent @event)
    {
        _logger.LogInformation(
            "Handling PaymentProcessedEvent for Order {OrderId}, Success: {IsSuccessful}",
            @event.OrderId, @event.IsSuccessful);

        var newStatus = @event.IsSuccessful ? OrderStatus.Paid : OrderStatus.PaymentFailed;

        var result = await _orderService.UpdateStatusAsync(@event.OrderId, newStatus);

        if (result)
        {
            _logger.LogInformation(
                "Order {OrderId} status updated to {Status}",
                @event.OrderId, newStatus);
        }
        else
        {
            _logger.LogWarning(
                "Failed to update order {OrderId} status - order not found",
                @event.OrderId);
        }
    }
}
