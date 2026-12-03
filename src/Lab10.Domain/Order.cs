namespace Lab10.Domain;

public sealed class DomainRuleViolationException(string message) : Exception(message);
public sealed class Product(string name, decimal price)
{
    public string Name { get; } = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Product name is required.", nameof(name)) : name.Trim();
    public decimal Price { get; } = price > 0 ? price : throw new ArgumentOutOfRangeException(nameof(price));
}
public sealed class OrderItem(Product product, int quantity)
{
    public Product Product { get; } = product ?? throw new ArgumentNullException(nameof(product));
    public int Quantity { get; } = quantity > 0 ? quantity : throw new ArgumentOutOfRangeException(nameof(quantity));
    public decimal Total => Product.Price * Quantity;
}
public enum OrderStatus { Created, Paid, Cancelled }
public sealed class Order
{
    private readonly List<OrderItem> _items = new();
    public IReadOnlyList<OrderItem> Items => _items;
    public OrderStatus Status { get; private set; } = OrderStatus.Created;
    public decimal Total => _items.Sum(x => x.Total);
    public void AddItem(Product product, int quantity)
    {
        if (Status != OrderStatus.Created) throw new InvalidOperationException("Only a created order can be changed.");
        _items.Add(new OrderItem(product, quantity));
    }
    public void Pay()
    {
        if (Status == OrderStatus.Cancelled) throw new DomainRuleViolationException("Cancelled order cannot be paid.");
        if (Status != OrderStatus.Created) throw new InvalidOperationException("Order has already been paid.");
        if (_items.Count == 0) throw new DomainRuleViolationException("An order must contain at least one item.");
        Status = OrderStatus.Paid;
    }
    public void Cancel() { if (Status != OrderStatus.Created) throw new InvalidOperationException("Only a created order can be cancelled."); Status = OrderStatus.Cancelled; }
}
