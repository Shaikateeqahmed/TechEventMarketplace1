namespace Ordering.API;

public class Order
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; } // Points back to the event in the Catalog
    public string CustomerEmail { get; set; } = string.Empty;
    public int TicketQuantity { get; set; }
    public DateTimeOffset OrderDate { get; set; }
    public string Status { get; set; } = "Pending"; // Starts as Pending
}