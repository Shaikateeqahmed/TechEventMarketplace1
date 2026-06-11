using MassTransit;
using Microsoft.EntityFrameworkCore;
using Contracts;

namespace Catalog.API;

public class OrderSubmittedConsumer : IConsumer<OrderSubmittedEvent>
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<OrderSubmittedConsumer> _logger;

    public OrderSubmittedConsumer(AppDbContext dbContext, ILogger<OrderSubmittedConsumer> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OrderSubmittedEvent> context)
    {
        var message = context.Message;
        _logger.LogInformation("📨 [Catalog API] Processing inventory for Order: {OrderId} (Requested: {Qty} tickets)", 
            message.OrderId, message.Quantity);

        // 1. Fetch the actual event tracking row from SQLite
        var targetEvent = await _dbContext.Events.FindAsync(message.EventId);

        bool isValid = false;
        string reason;

        if (targetEvent == null)
        {
            reason = "Event ID not found in catalog.";
        }
        // 2. Core State Check: Is there enough remaining stock?
        else if (targetEvent.AvailableTickets < message.Quantity)
        {
            reason = $"Sold Out! Only {targetEvent.AvailableTickets} tickets available, but {message.Quantity} were requested.";
        }
        else
        {
            // 3. Deduct Inventory: Modify state safely
            targetEvent.AvailableTickets -= message.Quantity;
            await _dbContext.SaveChangesAsync(); // Save updated inventory back to catalog.db

            isValid = true;
            reason = $"Inventory locked successfully. Remaining stock: {targetEvent.AvailableTickets}";
        }

        _logger.LogInformation("🔍 [Catalog API] Verification result for Order {OrderId}: {Reason}", message.OrderId, reason);

        // 4. Send the final verdict back onto RabbitMQ
        await context.Publish(new OrderValidationResultEvent
        {
            OrderId = message.OrderId,
            IsValid = isValid,
            Reason = reason
        });
    }
}