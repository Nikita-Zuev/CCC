namespace OnlineStore.Domain;

public sealed class ReturnConflictException(string message) : Exception(message);

public enum ReturnStatus
{
    Pending,
    Approved,
    Rejected
}

public sealed class ReturnItem
{
    public Guid Id { get; }
    public string ProductName { get; }
    public decimal UnitPrice { get; }
    public int Quantity { get; }
    public decimal Total => UnitPrice * Quantity;

    public ReturnItem(string productName, decimal unitPrice, int quantity, Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(productName))
            throw new ArgumentException("Product name is required.", nameof(productName));
        if (unitPrice <= 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price must be greater than zero.");
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");

        Id = id ?? Guid.NewGuid();
        ProductName = productName.Trim();
        UnitPrice = unitPrice;
        Quantity = quantity;
    }
}

public sealed class ReturnRequest
{
    private readonly List<ReturnItem> _items = new();

    public Guid Id { get; }
    public Guid OrderId { get; }
    public string Reason { get; }
    public ReturnStatus Status { get; private set; } = ReturnStatus.Pending;
    public string? DecisionNote { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }
    public IReadOnlyList<ReturnItem> Items => _items;
    public decimal RefundTotal => _items.Sum(x => x.Total);

    public event Action<ReturnRequest>? ReturnApproved;
    public event Action<ReturnRequest>? ReturnRejected;

    public ReturnRequest(Guid orderId, string reason, Guid? id = null, DateTimeOffset? createdAtUtc = null)
    {
        if (orderId == Guid.Empty)
            throw new ArgumentException("OrderId cannot be empty.", nameof(orderId));
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Return reason is required.", nameof(reason));

        Id = id ?? Guid.NewGuid();
        OrderId = orderId;
        Reason = reason.Trim();
        CreatedAtUtc = createdAtUtc ?? DateTimeOffset.UtcNow;
    }

    public static ReturnRequest Rehydrate(
        Guid id,
        Guid orderId,
        string reason,
        ReturnStatus status,
        string? decisionNote,
        DateTimeOffset createdAtUtc,
        DateTimeOffset? resolvedAtUtc,
        IEnumerable<ReturnItem> items)
    {
        var request = new ReturnRequest(orderId, reason, id, createdAtUtc);
        request._items.AddRange(items);
        request.Status = status;
        request.DecisionNote = decisionNote;
        request.ResolvedAtUtc = resolvedAtUtc;
        return request;
    }

    public ReturnItem AddItem(string productName, decimal unitPrice, int quantity)
    {
        if (Status != ReturnStatus.Pending)
            throw new ReturnConflictException($"Cannot add items to a return request in status '{Status}'.");

        var item = new ReturnItem(productName, unitPrice, quantity);
        _items.Add(item);
        return item;
    }

    public void Approve(string? note = null)
    {
        if (Status != ReturnStatus.Pending)
            throw new ReturnConflictException($"Return request is already finalized with status '{Status}'.");
        if (_items.Count == 0)
            throw new DomainRuleViolationException("Cannot approve a return request without at least one item.");

        Status = ReturnStatus.Approved;
        DecisionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        ResolvedAtUtc = DateTimeOffset.UtcNow;
        ReturnApproved?.Invoke(this);
    }

    public void Reject(string? note = null)
    {
        if (Status != ReturnStatus.Pending)
            throw new ReturnConflictException($"Return request is already finalized with status '{Status}'.");

        Status = ReturnStatus.Rejected;
        DecisionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        ResolvedAtUtc = DateTimeOffset.UtcNow;
        ReturnRejected?.Invoke(this);
    }
}
