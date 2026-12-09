using OnlineStore.Domain;

namespace OnlineStore.Api.Data;

public static class ReturnPersistenceMapper
{
    public static ReturnRequestRow ToRow(ReturnRequest request) => new()
    {
        Id = request.Id,
        OrderId = request.OrderId,
        Reason = request.Reason,
        Status = request.Status.ToString(),
        DecisionNote = request.DecisionNote,
        CreatedAtUtc = request.CreatedAtUtc,
        ResolvedAtUtc = request.ResolvedAtUtc,
        Items = request.Items.Select(i => new ReturnItemRow
        {
            Id = i.Id,
            ReturnRequestRowId = request.Id,
            ProductName = i.ProductName,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice
        }).ToList()
    };

    public static ReturnRequest ToDomain(ReturnRequestRow row)
    {
        var status = Enum.Parse<ReturnStatus>(row.Status, ignoreCase: true);
        var items = row.Items.Select(i => new ReturnItem(i.ProductName, i.UnitPrice, i.Quantity, i.Id));
        return ReturnRequest.Rehydrate(
            row.Id,
            row.OrderId,
            row.Reason,
            status,
            row.DecisionNote,
            row.CreatedAtUtc,
            row.ResolvedAtUtc,
            items);
    }
}
