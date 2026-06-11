using MassTransit;

namespace Ordering.API;
using Contracts;

public class OrderValidationConsumer : IConsumer<OrderValidationResultEvent>
{
    private readonly OrderDbContext _db;
    private readonly ILogger<OrderValidationConsumer> _logger;

    public OrderValidationConsumer(OrderDbContext db, ILogger<OrderValidationConsumer> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OrderValidationResultEvent> context)
    {
        var result = context.Message;

        var order = await _db.Orders.FindAsync(result.OrderId);
        if (order != null)
        {
            // Update the status column using the message reply
            order.Status = result.IsValid ? "Approved" : "Rejected - " + result.Reason;
            await _db.SaveChangesAsync();

            _logger.LogWarning("🏁 [Ordering API] Order {OrderId} execution completed. Final Status: {Status}", 
                order.Id, order.Status);
        }
    }
}