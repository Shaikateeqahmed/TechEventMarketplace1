namespace Contracts;

// 1. Sent by Ordering.API when a user clicks buy
public record OrderSubmittedEvent
{
    public Guid OrderId { get; init; }
    public Guid EventId { get; init; }
    public int Quantity { get; init; }
}

// 2. Sent by Catalog.API after checking its SQLite database
public record OrderValidationResultEvent
{
    public Guid OrderId { get; init; }
    public bool IsValid { get; init; }
    public string Reason { get; init; } = string.Empty;
}