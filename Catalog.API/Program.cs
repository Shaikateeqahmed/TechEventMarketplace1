using Catalog.API;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

// 1. Create a builder that sets up your server configuration
var builder = WebApplication.CreateBuilder(args);

// 2. Get the SQLite connection string from appsettings.json
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// 3. Register the AppDbContext to use the SQLite driver
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddMassTransit(x =>
{
    // Register the database validator consumer
    x.AddConsumer<OrderSubmittedConsumer>();

    // 🔥 Switch from UsingInMemory to UsingRabbitMq
    x.UsingRabbitMq((context, cfg) =>
    {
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
        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("Catalog-Service"))
        .AddAspNetCoreInstrumentation()
        .AddEntityFrameworkCoreInstrumentation()
        .AddSource("MassTransit") // MassTransit natively propagates the Trace ID across RabbitMQ!
        .AddOtlpExporter(options =>
        {
            options.Endpoint = new Uri("http://localhost:4317");
        }));

// 4. Build the app instance
var app = builder.Build();

// 5. GET Endpoint: Fetch all tech events directly from the SQLite database file
app.MapGet("/api/events", async (AppDbContext db) =>
{
    var events = await db.Events.ToListAsync();
    return Results.Ok(events);
});

// 6. POST Endpoint: Allow adding a new tech event to the database
app.MapPost("/api/events", async (Catalog.API.Event newEvent, AppDbContext db) =>
{
    newEvent.Id = Guid.NewGuid(); // Assign a fresh unique identifier
    
    db.Events.Add(newEvent);      // Tell EF Core to track this new item
    await db.SaveChangesAsync();  // Commit and save it inside your catalog.db file
    
    return Results.Created($"/api/events/{newEvent.Id}", newEvent);
});

// Run the server
app.Run();