using OnlineStore.Api.Contracts;
using OnlineStore.Domain;

namespace OnlineStore.Api.Data;

public static class OrderPersistenceMapper
{
    public static OrderRow ToRow(Order order) => new()
    {
        Id = order.Id,
        CustomerId = order.CustomerId,
        Status = order.Status.ToString(),
        CreatedAtUtc = order.CreatedAtUtc,
        PaidAtUtc = order.PaidAtUtc,
        Lines = order.Items.Select(i => new OrderLineRow
        {
            Id = Guid.NewGuid(),
            OrderRowId = order.Id,
            ProductName = i.Product.Name,
            Quantity = i.Quantity,
            UnitPrice = i.Product.Price
        }).ToList()
    };

    public static Order ToDomain(OrderRow row)
    {
        var status = Enum.Parse<OrderStatus>(row.Status, ignoreCase: true);
        return Order.Rehydrate(
            row.Id,
            row.CustomerId,
            status,
            row.CreatedAtUtc,
            row.PaidAtUtc,
            row.Lines.Select(l => (l.ProductName, l.UnitPrice, l.Quantity)));
    }

    public static OrderResponse ToResponse(OrderRow row)
    {
        var items = row.Lines
            .Select(l => new OrderItemResponse(l.ProductName, l.UnitPrice, l.Quantity, l.UnitPrice * l.Quantity))
            .ToList();

        return new OrderResponse(
            row.Id,
            row.CustomerId,
            row.Status,
            items.Sum(i => i.Total),
            row.CreatedAtUtc,
            row.PaidAtUtc,
            items);
    }
}
