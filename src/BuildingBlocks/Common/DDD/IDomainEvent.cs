using MediatR;

namespace Common.DDD;

/// <summary>
/// Marker interface for domain events.
/// Domain events are raised within an aggregate and handled in-process.
/// They implement INotification for MediatR compatibility.
/// </summary>
public interface IDomainEvent : INotification
{
    Guid Id { get; }
    DateTime OccurredAt { get; }
}

/// <summary>
/// Base class for domain events with common properties
/// </summary>
public abstract record DomainEvent : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}
