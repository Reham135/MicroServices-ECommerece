using EventBus.Abstractions;
using EventBus.Events;
using MediatR;
using OrderService.Application.Commands;
using OrderService.Domain.Aggregates;

namespace OrderService.IntegrationEventHandlers;

/// <summary>
/// Handles PaymentProcessedEvent from PaymentService via RabbitMQ
/// </summary>
public class PaymentProcessedEventHandler : IIntegrationEventHandler<PaymentProcessedEvent>
{
    private readonly IMediator _mediator;
    private readonly ILogger<PaymentProcessedEventHandler> _logger;

    public PaymentProcessedEventHandler(
        IMediator mediator,
        ILogger<PaymentProcessedEventHandler> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task HandleAsync(PaymentProcessedEvent @event)
    {
        _logger.LogInformation(
            "Handling PaymentProcessedEvent for Order {OrderId}, Success: {IsSuccessful}",
            @event.OrderId, @event.IsSuccessful);

        var newStatus = @event.IsSuccessful ? OrderStatus.Paid : OrderStatus.PaymentFailed;

        try
        {
            var command = new UpdateOrderStatusCommand(@event.OrderId, newStatus);
            await _mediator.Send(command);

            _logger.LogInformation(
                "Order {OrderId} status updated to {Status}",
                @event.OrderId, newStatus);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Failed to update order {OrderId} status",
                @event.OrderId);
        }
    }
}
