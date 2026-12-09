using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace OnlineStore.Domain;

public interface INotificationService
{
    void Notify(string message);
}

public sealed class ConsoleNotificationService : INotificationService
{
    public void Notify(string message) => Console.WriteLine($"NOTIFICATION: {message}");
}

public sealed class InMemoryNotificationService : INotificationService
{
    private readonly ConcurrentQueue<string> _messages = new();
    public IReadOnlyCollection<string> Messages => _messages.ToArray();
    public void Notify(string message) => _messages.Enqueue(message);
}

public interface IOrderRepository
{
    IReadOnlyList<Order> GetAll(OrderStatus? status = null);
    Order? GetById(Guid id);
    void Add(Order order);
    object SyncRoot { get; }
}

public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();
    public object SyncRoot { get; } = new();

    public IReadOnlyList<Order> GetAll(OrderStatus? status = null)
    {
        lock (SyncRoot)
        {
            IEnumerable<Order> query = _orders.Values.OrderBy(o => o.CreatedAtUtc);
            if (status.HasValue)
                query = query.Where(o => o.Status == status.Value);
            return query.ToList();
        }
    }

    public Order? GetById(Guid id)
    {
        lock (SyncRoot)
        {
            return _orders.TryGetValue(id, out var order) ? order : null;
        }
    }

    public void Add(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        lock (SyncRoot)
        {
            if (!_orders.TryAdd(order.Id, order))
                throw new OrderConflictException($"Order '{order.Id}' already exists.");
        }
    }
}

public sealed record OrderItemInput(string ProductName, decimal Price, int Quantity);

public sealed class OrderApplicationService(
    IOrderRepository repository,
    INotificationService notifications,
    ILogger<OrderApplicationService> logger)
{
    public IReadOnlyList<Order> GetOrders(OrderStatus? status = null) => repository.GetAll(status);

    public Order GetOrderById(Guid id)
    {
        return repository.GetById(id)
            ?? throw new EntityNotFoundException($"Order '{id}' was not found.");
    }

    public Order CreateOrder(Guid customerId, IReadOnlyCollection<OrderItemInput> items)
    {
        if (customerId == Guid.Empty)
            throw new DomainRuleViolationException("CustomerId must be a valid non-empty GUID.");
        if (items is null || items.Count == 0)
            throw new DomainRuleViolationException("An order must contain at least one item.");

        var order = new Order(customerId);
        foreach (var item in items)
        {
            var product = new Product(item.ProductName, item.Price);
            order.AddItem(product, item.Quantity);
        }

        order.OrderPaid += paidOrder =>
        {
            notifications.Notify($"Order {paidOrder.Id} paid: {paidOrder.Total:F2}");
            logger.LogInformation("Domain event OrderPaid handled for Order {OrderId} (Total: {OrderTotal})", paidOrder.Id, paidOrder.Total);
        };

        repository.Add(order);
        logger.LogInformation("Created Order {OrderId} for Customer {CustomerId} with {ItemCount} items (Total: {OrderTotal})",
            order.Id, order.CustomerId, order.Items.Count, order.Total);
        return order;
    }

    public Order PayOrder(Guid id)
    {
        lock (repository.SyncRoot)
        {
            var order = repository.GetById(id)
                ?? throw new EntityNotFoundException($"Order '{id}' was not found.");

            try
            {
                order.Pay();
                logger.LogInformation("Order {OrderId} paid successfully with total {OrderTotal}", order.Id, order.Total);
                return order;
            }
            catch (Exception ex) when (ex is DomainRuleViolationException or OrderConflictException)
            {
                logger.LogWarning(ex, "Payment rejected for Order {OrderId} with status {OrderStatus}", order.Id, order.Status);
                throw;
            }
        }
    }

    public Order CancelOrder(Guid id)
    {
        lock (repository.SyncRoot)
        {
            var order = repository.GetById(id)
                ?? throw new EntityNotFoundException($"Order '{id}' was not found.");

            order.Cancel();
            logger.LogInformation("Order {OrderId} cancelled", order.Id);
            return order;
        }
    }
}
