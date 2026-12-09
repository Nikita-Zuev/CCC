using Microsoft.EntityFrameworkCore;
using OnlineStore.Api.Contracts;
using OnlineStore.Api.Data;
using OnlineStore.Domain;

namespace OnlineStore.Api.Services;

public sealed class ReturnApplicationService(
    OnlineStoreDbContext db,
    INotificationService notifications,
    ILogger<ReturnApplicationService> logger)
{
    public async Task<IReadOnlyList<ReturnRequest>> GetAllAsync(ReturnStatus? status, CancellationToken cancellationToken)
    {
        IQueryable<ReturnRequestRow> query = db.ReturnRequests
            .AsNoTracking()
            .Include(r => r.Items);

        if (status.HasValue)
        {
            var statusText = status.Value.ToString();
            query = query.Where(r => r.Status == statusText);
        }

        var rows = await query.ToListAsync(cancellationToken);
        return rows
            .OrderBy(r => r.CreatedAtUtc)
            .Select(ReturnPersistenceMapper.ToDomain)
            .ToList();
    }

    public async Task<ReturnRequest> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await db.ReturnRequests
            .AsNoTracking()
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException($"Return request '{id}' was not found.");

        return ReturnPersistenceMapper.ToDomain(row);
    }

    public async Task<ReturnRequest> CreateAsync(CreateReturnRequestDto dto, CancellationToken cancellationToken)
    {
        if (dto.OrderId == Guid.Empty)
            throw new DomainRuleViolationException("OrderId must be a valid non-empty GUID.");

        var orderRow = await db.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == dto.OrderId, cancellationToken)
            ?? throw new EntityNotFoundException($"Order '{dto.OrderId}' was not found.");

        if (!string.Equals(orderRow.Status, OrderStatus.Paid.ToString(), StringComparison.OrdinalIgnoreCase))
            throw new ReturnConflictException($"Return request can only be created for a paid order (current order status: '{orderRow.Status}').");

        var request = new ReturnRequest(dto.OrderId, dto.Reason);
        if (dto.Items is not null)
        {
            foreach (var item in dto.Items)
            {
                request.AddItem(item.ProductName, item.UnitPrice, item.Quantity);
            }
        }

        db.ReturnRequests.Add(ReturnPersistenceMapper.ToRow(request));
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Created ReturnRequest {ReturnId} for Order {OrderId} with {ItemCount} items",
            request.Id, request.OrderId, request.Items.Count);
        return request;
    }

    public async Task<ReturnRequest> AddItemAsync(Guid id, AddReturnItemRequestDto dto, CancellationToken cancellationToken)
    {
        var row = await db.ReturnRequests
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException($"Return request '{id}' was not found.");

        var domain = ReturnPersistenceMapper.ToDomain(row);
        var addedItem = domain.AddItem(dto.ProductName, dto.UnitPrice, dto.Quantity);

        var itemRow = new ReturnItemRow
        {
            Id = addedItem.Id,
            ReturnRequestRowId = row.Id,
            ProductName = addedItem.ProductName,
            Quantity = addedItem.Quantity,
            UnitPrice = addedItem.UnitPrice
        };
        db.ReturnItems.Add(itemRow);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Added ReturnItem {ProductName} (x{Qty}) to ReturnRequest {ReturnId}",
            addedItem.ProductName, addedItem.Quantity, domain.Id);
        return domain;
    }

    public async Task<ReturnRequest> ApproveAsync(Guid id, string? note, CancellationToken cancellationToken)
    {
        var row = await db.ReturnRequests
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException($"Return request '{id}' was not found.");

        var domain = ReturnPersistenceMapper.ToDomain(row);
        domain.ReturnApproved += approved =>
        {
            notifications.Notify($"Return {approved.Id} approved. Refund total: {approved.RefundTotal:F2}");
            logger.LogInformation("ReturnRequest {ReturnId} approved with refund {RefundTotal}", approved.Id, approved.RefundTotal);
        };

        domain.Approve(note);

        row.Status = domain.Status.ToString();
        row.DecisionNote = domain.DecisionNote;
        row.ResolvedAtUtc = domain.ResolvedAtUtc;
        await db.SaveChangesAsync(cancellationToken);

        return domain;
    }

    public async Task<ReturnRequest> RejectAsync(Guid id, string? note, CancellationToken cancellationToken)
    {
        var row = await db.ReturnRequests
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException($"Return request '{id}' was not found.");

        var domain = ReturnPersistenceMapper.ToDomain(row);
        domain.ReturnRejected += rejected =>
        {
            notifications.Notify($"Return {rejected.Id} rejected.");
            logger.LogInformation("ReturnRequest {ReturnId} rejected", rejected.Id);
        };

        domain.Reject(note);

        row.Status = domain.Status.ToString();
        row.DecisionNote = domain.DecisionNote;
        row.ResolvedAtUtc = domain.ResolvedAtUtc;
        await db.SaveChangesAsync(cancellationToken);

        return domain;
    }
}
