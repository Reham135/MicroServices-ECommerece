namespace EventBus.Events;

public class PaymentProcessedEvent : IntegrationEvent
{
    public Guid OrderId { get; set; }
    public Guid PaymentId { get; set; }
    public bool IsSuccessful { get; set; }
    public string? FailureReason { get; set; }
    public DateTime ProcessedAt { get; set; }
}
