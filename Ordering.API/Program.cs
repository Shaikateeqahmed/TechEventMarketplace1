using Ordering.API;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using MassTransit;
using Contracts;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

// Setup Database Connection String
builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseSqlite("Data Source=orders.db"));

// Setup MassTransit Producer & Response Listener
builder.Services.AddMassTransit(x =>
{
    // Register the listener consumer
    x.AddConsumer<OrderValidationConsumer>();

    // 🔥 Switch from UsingInMemory to UsingRabbitMq
    x.UsingRabbitMq((context, cfg) =>
    {
        // Tell MassTransit where your Docker container lives
        cfg.Host("localhost", "/", h =>
        {
            h.Username("guest");
            h.Password("guest");
        });

        cfg.ConfigureEndpoints(context);
    });
});

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("Ordering-Service")) // use "Catalog-Service" in the other app
        .AddAspNetCoreInstrumentation()                 // Tracks incoming HTTP traffic
        .AddEntityFrameworkCoreInstrumentation()        // Tracks your SQLite database queries
        .AddSource("MassTransit")                       // 🔥 Natively tracks all your RabbitMQ events!
        .AddOtlpExporter(options =>
        {
            options.Endpoint = new Uri("http://localhost:4317"); // Sends directly to your Jaeger Docker container
        }));

var app = builder.Build();

// REST HTTP Routes
app.MapPost("/api/orders", async (CreateOrderRequest request, OrderDbContext db, IPublishEndpoint publishEndpoint) =>
{
    // Explicit Validation Check
    var validationContext = new ValidationContext(request);
    var validationResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
    bool isValid = Validator.TryValidateObject(request, validationContext, validationResults, true);

    if (!isValid)
    {
        var errors = validationResults.ToDictionary(
            r => r.MemberNames.FirstOrDefault() ?? "Error",
            r => new[] { r.ErrorMessage ?? "Invalid value" }
        );
        return Results.ValidationProblem(errors);
    }

    // Step 1: Initialize transaction tracking record as Pending
    var newOrder = new Order
    {
        Id = Guid.NewGuid(),
        EventId = request.EventId!.Value,
        CustomerEmail = request.CustomerEmail,
        TicketQuantity = request.TicketQuantity,
        OrderDate = DateTimeOffset.UtcNow,
        Status = "Pending"
    };

    db.Orders.Add(newOrder);
    await db.SaveChangesAsync();

    // Step 2: Broadcast request out onto the message bus broker
    await publishEndpoint.Publish(new OrderSubmittedEvent 
    { 
        OrderId = newOrder.Id, 
        EventId = newOrder.EventId,
        Quantity = newOrder.TicketQuantity
    });

    return Results.Created($"/api/orders/{newOrder.Id}", newOrder);
});

app.MapGet("/api/orders", async (OrderDbContext db) =>
{
    var orders = await db.Orders.ToListAsync();
    return Results.Ok(orders);
});

app.Run();