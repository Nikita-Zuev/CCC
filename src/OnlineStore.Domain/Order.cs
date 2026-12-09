namespace OnlineStore.Domain;

public sealed class DomainRuleViolationException(string message) : Exception(message);

public sealed class EntityNotFoundException(string message) : Exception(message);

public sealed class OrderConflictException(string message) : Exception(message);

public sealed class Product
{
    public string Name { get; }
    public decimal Price { get; }

    public Product(string name, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name is required.", nameof(name));
        if (price <= 0)
            throw new ArgumentOutOfRangeException(nameof(price), "Product price must be greater than zero.");

        Name = name.Trim();
        Price = price;
    }
}

public sealed class OrderItem
{
    public Product Product { get; }
    public int Quantity { get; }
    public decimal Total => Product.Price * Quantity;

    public OrderItem(Product product, int quantity)
    {
        Product = product ?? throw new ArgumentNullException(nameof(product));
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");

        Quantity = quantity;
    }
}

public enum OrderStatus
{
    Created,
    Paid,
    Cancelled
}

public sealed class Order
{
    private readonly List<OrderItem> _items = new();

    public Guid Id { get; }
    public Guid CustomerId { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public DateTimeOffset? PaidAtUtc { get; private set; }
    public IReadOnlyList<OrderItem> Items => _items;
    public OrderStatus Status { get; private set; } = OrderStatus.Created;
    public decimal Total => _items.Sum(x => x.Total);

    public event Action<Order>? OrderPaid;
    public event Action<Order>? OrderCancelled;

    public Order(Guid customerId, Guid? id = null, DateTimeOffset? createdAtUtc = null)
    {
        if (customerId == Guid.Empty)
            throw new ArgumentException("CustomerId cannot be empty.", nameof(customerId));

        Id = id ?? Guid.NewGuid();
        CustomerId = customerId;
        CreatedAtUtc = createdAtUtc ?? DateTimeOffset.UtcNow;
    }

    public static Order Rehydrate(
        Guid id,
        Guid customerId,
        OrderStatus status,
        DateTimeOffset createdAtUtc,
        DateTimeOffset? paidAtUtc,
        IEnumerable<(string ProductName, decimal UnitPrice, int Quantity)> lines)
    {
        var order = new Order(customerId, id, createdAtUtc);
        foreach (var line in lines)
        {
            order._items.Add(new OrderItem(new Product(line.ProductName, line.UnitPrice), line.Quantity));
        }
        order.Status = status;
        order.PaidAtUtc = paidAtUtc;
        return order;
    }

    public void AddItem(Product product, int quantity)
    {
        if (Status != OrderStatus.Created)
            throw new OrderConflictException("Only a created order can be modified.");

        _items.Add(new OrderItem(product, quantity));
    }

    public void Pay()
    {
        if (Status == OrderStatus.Paid)
            throw new OrderConflictException("Order has already been paid.");
        if (Status == OrderStatus.Cancelled)
            throw new OrderConflictException("Cancelled order cannot be paid.");
        if (_items.Count == 0)
            throw new DomainRuleViolationException("An order must contain at least one item.");

        Status = OrderStatus.Paid;
        PaidAtUtc = DateTimeOffset.UtcNow;
        OrderPaid?.Invoke(this);
    }

    public void Cancel()
    {
        if (Status != OrderStatus.Created)
            throw new OrderConflictException("Only a created order can be cancelled.");

        Status = OrderStatus.Cancelled;
        OrderCancelled?.Invoke(this);
    }
}
