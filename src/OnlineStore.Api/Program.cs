using Microsoft.EntityFrameworkCore;
using OnlineStore.Api.Contracts;
using OnlineStore.Api.Data;
using OnlineStore.Api.Endpoints;
using OnlineStore.Api.Services;
using OnlineStore.Domain;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddDbContext<OnlineStoreDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=onlinestore.db"));
builder.Services.AddSingleton<INotificationService, ConsoleNotificationService>();
builder.Services.AddScoped<ReturnApplicationService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/orders", async (string? status, OnlineStoreDbContext db, CancellationToken cancellationToken) =>
{
    IQueryable<OrderRow> query = db.Orders
        .AsNoTracking()
        .Include(o => o.Lines);

    if (!string.IsNullOrWhiteSpace(status))
    {
        if (!Enum.TryParse<OrderStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            return Results.BadRequest(new
            {
                error = $"Invalid status '{status}'. Allowed values: {string.Join(", ", Enum.GetNames<OrderStatus>())}."
            });
        }

        var normalizedStatus = parsedStatus.ToString();
        query = query.Where(o => o.Status == normalizedStatus);
    }

    var rows = await query.ToListAsync(cancellationToken);
    var response = rows
        .OrderBy(o => o.CreatedAtUtc)
        .Select(OrderPersistenceMapper.ToResponse)
        .ToList();

    return Results.Ok(response);
});

app.MapGet("/orders/{id:guid}", async (Guid id, OnlineStoreDbContext db, CancellationToken cancellationToken) =>
{
    var row = await db.Orders
        .AsNoTracking()
        .Include(o => o.Lines)
        .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    if (row is null)
        return Results.NotFound(new { error = $"Order '{id}' was not found." });

    return Results.Ok(OrderPersistenceMapper.ToResponse(row));
});

app.MapPost("/orders", async (CreateOrderRequest? request, OnlineStoreDbContext db, CancellationToken cancellationToken) =>
{
    if (request is null)
        return Results.BadRequest(new { error = "Request body is required." });

    if (request.CustomerId == Guid.Empty)
        return Results.BadRequest(new { error = "CustomerId must be a non-empty GUID." });

    if (request.Items is null || request.Items.Count == 0)
        return Results.BadRequest(new { error = "At least one order item is required." });

    try
    {
        var order = new Order(request.CustomerId);
        foreach (var item in request.Items)
        {
            order.AddItem(new Product(item.ProductName, item.Price), item.Quantity);
        }

        var row = OrderPersistenceMapper.ToRow(order);
        db.Orders.Add(row);
        await db.SaveChangesAsync(cancellationToken);

        return Results.Created($"/orders/{order.Id}", OrderResponse.FromDomain(order));
    }
    catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException or DomainRuleViolationException)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/orders/{id:guid}/pay", async (
    Guid id,
    OnlineStoreDbContext db,
    INotificationService notifications,
    ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    var row = await db.Orders
        .Include(o => o.Lines)
        .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    if (row is null)
        return Results.NotFound(new { error = $"Order '{id}' was not found." });

    try
    {
        var order = OrderPersistenceMapper.ToDomain(row);
        order.OrderPaid += paid =>
        {
            notifications.Notify($"Order {paid.Id} paid: {paid.Total:F2}");
            logger.LogInformation("Order {OrderId} paid with total {OrderTotal}", paid.Id, paid.Total);
        };

        order.Pay();

        row.Status = order.Status.ToString();
        row.PaidAtUtc = order.PaidAtUtc;
        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(OrderResponse.FromDomain(order));
    }
    catch (OrderConflictException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (DomainRuleViolationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/orders/{id:guid}/cancel", async (Guid id, OnlineStoreDbContext db, CancellationToken cancellationToken) =>
{
    var row = await db.Orders
        .Include(o => o.Lines)
        .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    if (row is null)
        return Results.NotFound(new { error = $"Order '{id}' was not found." });

    try
    {
        var order = OrderPersistenceMapper.ToDomain(row);
        order.Cancel();

        row.Status = order.Status.ToString();
        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(OrderResponse.FromDomain(order));
    }
    catch (OrderConflictException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
});

app.MapReturnEndpoints();

app.Run();

public partial class Program;
