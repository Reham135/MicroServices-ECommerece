namespace OrderService.Domain.Exceptions;

/// <summary>
/// Exception thrown when domain rules are violated
/// </summary>
public class OrderDomainException : Exception
{
    public OrderDomainException(string message) : base(message)
    {
    }

    public OrderDomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
