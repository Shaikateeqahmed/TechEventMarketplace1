using System.ComponentModel.DataAnnotations;

namespace Ordering.API;

public class CreateOrderRequest
{
    [Required(ErrorMessage = "Event ID is required.")]
    public Guid? EventId { get; set; }

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please provide a valid email address.")]
    public string CustomerEmail { get; set; } = string.Empty;

    [Range(1, 10, ErrorMessage = "You can purchase between 1 and 10 tickets per transaction.")]
    public int TicketQuantity { get; set; }
}