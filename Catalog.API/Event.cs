namespace Catalog.API;

public class Event
{
    // Guid stands for Globally Unique Identifier (a long string of random letters and numbers)
    public Guid Id { get; set; }
    
    // string handles text data
    public string Title { get; set; } = string.Empty;
    
    public string Description { get; set; } = string.Empty;
    
    // decimal is the best data type for money/prices to avoid rounding errors
    public decimal Price { get; set; }
    
    // DateTimeOffset handles dates and times, keeping track of time zones
    public DateTimeOffset Date { get; set; }
    
    public string Location { get; set; } = string.Empty;

    public int AvailableTickets { get; set; }
}