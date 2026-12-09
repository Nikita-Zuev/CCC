namespace OnlineStore.Api.Data;

public sealed class ReturnRequestRow
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? DecisionNote { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? ResolvedAtUtc { get; set; }
    public OrderRow? Order { get; set; }
    public List<ReturnItemRow> Items { get; set; } = [];
}

public sealed class ReturnItemRow
{
    public Guid Id { get; set; }
    public Guid ReturnRequestRowId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public ReturnRequestRow? ReturnRequest { get; set; }
}
