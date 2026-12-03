using Lab10.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

public interface INotificationService { void Notify(string message); }
public sealed class ConsoleNotificationService : INotificationService { public void Notify(string message) => Console.WriteLine($"NOTIFICATION: {message}"); }
public sealed class InMemoryNotificationService : INotificationService
{
    public List<string> Messages { get; } = new();
    public void Notify(string message) => Messages.Add(message);
}
public sealed class OrderApplicationService(INotificationService notifications, ILogger<OrderApplicationService> logger)
{
    public void Pay(Order order)
    {
        try
        {
            order.Pay();
            notifications.Notify($"Order paid: {order.Total:C}");
            logger.LogInformation("Order paid successfully with total {OrderTotal}", order.Total);
            logger.LogInformation("Customer notification sent for order with total {OrderTotal}", order.Total);
        }
        catch (Exception ex) when (ex is DomainRuleViolationException or InvalidOperationException)
        {
            logger.LogWarning(ex, "Payment rejected for order with status {OrderStatus}", order.Status);
            throw;
        }
    }
}

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSingleton<INotificationService, ConsoleNotificationService>();
builder.Services.AddTransient<OrderApplicationService>();
using IHost host = builder.Build();
var service = host.Services.GetRequiredService<OrderApplicationService>();
var order = new Order(); order.AddItem(new Product("Keyboard", 2499m), 1); service.Pay(order);
try { var cancelled = new Order(); cancelled.AddItem(new Product("Mouse", 399m), 1); cancelled.Cancel(); service.Pay(cancelled); }
catch (Exception ex) { Console.WriteLine($"Expected error: {ex.Message}"); }
