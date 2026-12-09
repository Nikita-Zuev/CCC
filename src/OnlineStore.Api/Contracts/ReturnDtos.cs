using OnlineStore.Domain;

namespace OnlineStore.Api.Contracts;

public sealed record CreateReturnItemDto(string ProductName, decimal UnitPrice, int Quantity);

public sealed record CreateReturnRequestDto(Guid OrderId, string Reason, List<CreateReturnItemDto>? Items = null);

public sealed record AddReturnItemRequestDto(string ProductName, decimal UnitPrice, int Quantity);

public sealed record ResolveReturnRequestDto(string? Note = null);

public sealed record ReturnItemResponse(Guid Id, string ProductName, decimal UnitPrice, int Quantity, decimal Total);

public sealed record ReturnRequestResponse(
    Guid Id,
    Guid OrderId,
    string Reason,
    string Status,
    string? DecisionNote,
    decimal RefundTotal,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ResolvedAtUtc,
    IReadOnlyList<ReturnItemResponse> Items)
{
    public static ReturnRequestResponse FromDomain(ReturnRequest request) => new(
        request.Id,
        request.OrderId,
        request.Reason,
        request.Status.ToString(),
        request.DecisionNote,
        request.RefundTotal,
        request.CreatedAtUtc,
        request.ResolvedAtUtc,
        request.Items.Select(i => new ReturnItemResponse(i.Id, i.ProductName, i.UnitPrice, i.Quantity, i.Total)).ToList());
}
