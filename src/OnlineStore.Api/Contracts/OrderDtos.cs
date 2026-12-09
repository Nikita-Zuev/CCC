using OnlineStore.Domain;

namespace OnlineStore.Api.Contracts;

public sealed record CreateOrderItemRequest(string ProductName, decimal Price, int Quantity);

public sealed record CreateOrderRequest(Guid CustomerId, List<CreateOrderItemRequest> Items);

public sealed record OrderItemResponse(string ProductName, decimal Price, int Quantity, decimal Total);

public sealed record OrderResponse(
    Guid Id,
    Guid CustomerId,
    string Status,
    decimal Total,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? PaidAtUtc,
    IReadOnlyList<OrderItemResponse> Items)
{
    public static OrderResponse FromDomain(Order order) => new(
        order.Id,
        order.CustomerId,
        order.Status.ToString(),
        order.Total,
        order.CreatedAtUtc,
        order.PaidAtUtc,
        order.Items.Select(i => new OrderItemResponse(i.Product.Name, i.Product.Price, i.Quantity, i.Total)).ToList());
}
