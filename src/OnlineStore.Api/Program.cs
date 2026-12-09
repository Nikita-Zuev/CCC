using OnlineStore.Api.Contracts;
using OnlineStore.Domain;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
builder.Services.AddSingleton<INotificationService, ConsoleNotificationService>();
builder.Services.AddScoped<OrderApplicationService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/orders", (string? status, OrderApplicationService orderService) =>
{
    OrderStatus? parsedStatus = null;
    if (!string.IsNullOrWhiteSpace(status))
    {
        if (!Enum.TryParse<OrderStatus>(status, ignoreCase: true, out var statusValue))
        {
            return Results.BadRequest(new
            {
                error = $"Invalid status '{status}'. Allowed values: {string.Join(", ", Enum.GetNames<OrderStatus>())}."
            });
        }
        parsedStatus = statusValue;
    }

    var orders = orderService.GetOrders(parsedStatus)
        .Select(OrderResponse.FromDomain)
        .ToList();

    return Results.Ok(orders);
});

app.MapGet("/orders/{id:guid}", (Guid id, OrderApplicationService orderService) =>
{
    try
    {
        var order = orderService.GetOrderById(id);
        return Results.Ok(OrderResponse.FromDomain(order));
    }
    catch (EntityNotFoundException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
});

app.MapPost("/orders", (CreateOrderRequest? request, OrderApplicationService orderService) =>
{
    if (request is null)
        return Results.BadRequest(new { error = "Request body is required." });

    if (request.CustomerId == Guid.Empty)
        return Results.BadRequest(new { error = "CustomerId must be a non-empty GUID." });

    if (request.Items is null || request.Items.Count == 0)
        return Results.BadRequest(new { error = "At least one order item is required." });

    try
    {
        var items = request.Items
            .Select(i => new OrderItemInput(i.ProductName, i.Price, i.Quantity))
            .ToList();

        var created = orderService.CreateOrder(request.CustomerId, items);
        var response = OrderResponse.FromDomain(created);
        return Results.Created($"/orders/{created.Id}", response);
    }
    catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException or DomainRuleViolationException)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/orders/{id:guid}/pay", (Guid id, OrderApplicationService orderService) =>
{
    try
    {
        var paid = orderService.PayOrder(id);
        return Results.Ok(OrderResponse.FromDomain(paid));
    }
    catch (EntityNotFoundException ex)
    {
        return Results.NotFound(new { error = ex.Message });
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

app.MapPost("/orders/{id:guid}/cancel", (Guid id, OrderApplicationService orderService) =>
{
    try
    {
        var cancelled = orderService.CancelOrder(id);
        return Results.Ok(OrderResponse.FromDomain(cancelled));
    }
    catch (EntityNotFoundException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
    catch (OrderConflictException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
});

app.Run();

public partial class Program;
