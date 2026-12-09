using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OnlineStore.Api.Contracts;
using OnlineStore.Api.Data;
using OnlineStore.Domain;
using Xunit;

namespace OnlineStore.Tests;

public sealed class OrdersApiTests
{
    private static WebApplicationFactory<Program> CreateFactory(string dbPath, InMemoryNotificationService? notifications = null)
    {
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = $"Data Source={dbPath}"
                });
            });

            if (notifications is not null)
            {
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<INotificationService>();
                    services.AddSingleton<INotificationService>(notifications);
                });
            }
        });

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OnlineStoreDbContext>();
        db.Database.Migrate();
        return factory;
    }

    private static string CreateTempDbPath() =>
        Path.Combine(Path.GetTempPath(), $"onlinestore-lab12-{Guid.NewGuid():N}.db");

    private static void CleanupDb(string dbPath)
    {
        SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-shm", "-wal" })
        {
            var path = dbPath + suffix;
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task OpenApiDocument_IsAvailableInDevelopment()
    {
        var dbPath = CreateTempDbPath();
        try
        {
            await using var factory = CreateFactory(dbPath);
            using var client = factory.CreateClient();

            var response = await client.GetAsync("/openapi/v1.json");
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("/orders", body);
        }
        finally { CleanupDb(dbPath); }
    }

    [Fact]
    public async Task CreatedOrderAndMultipleLines_PersistAcrossApiRestart()
    {
        var dbPath = CreateTempDbPath();
        var notifications = new InMemoryNotificationService();
        Guid createdOrderId;

        try
        {
            // First API instance: create order with multiple lines and pay it
            await using (var firstInstance = CreateFactory(dbPath, notifications))
            using (var client1 = firstInstance.CreateClient())
            {
                var createRequest = new CreateOrderRequest(
                    Guid.NewGuid(),
                    [
                        new CreateOrderItemRequest("Mechanical Keyboard", 2499m, 1),
                        new CreateOrderItemRequest("USB-C Cable", 299m, 2)
                    ]);

                var createResponse = await client1.PostAsJsonAsync("/orders", createRequest);
                Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
                var created = await createResponse.Content.ReadFromJsonAsync<OrderResponse>();
                Assert.NotNull(created);
                createdOrderId = created!.Id;

                var payResponse = await client1.PostAsync($"/orders/{createdOrderId}/pay", null);
                Assert.Equal(HttpStatusCode.OK, payResponse.StatusCode);
                Assert.Single(notifications.Messages);
            }

            // Second completely fresh API instance pointing to the same SQLite database
            await using (var secondInstance = CreateFactory(dbPath))
            using (var client2 = secondInstance.CreateClient())
            {
                var fetched = await client2.GetFromJsonAsync<OrderResponse>($"/orders/{createdOrderId}");
                Assert.NotNull(fetched);
                Assert.Equal(createdOrderId, fetched!.Id);
                Assert.Equal("Paid", fetched.Status);
                Assert.Equal(2, fetched.Items.Count);
                Assert.Equal(3097m, fetched.Total);

                var paidOrders = await client2.GetFromJsonAsync<List<OrderResponse>>("/orders?status=Paid");
                Assert.NotNull(paidOrders);
                Assert.Single(paidOrders!);
                Assert.Equal(createdOrderId, paidOrders[0].Id);

                var repeatPay = await client2.PostAsync($"/orders/{createdOrderId}/pay", null);
                Assert.Equal(HttpStatusCode.Conflict, repeatPay.StatusCode);
            }
        }
        finally { CleanupDb(dbPath); }
    }

    [Fact]
    public async Task MissingOrder_Returns404_AndInvalidPayload_Returns400()
    {
        var dbPath = CreateTempDbPath();
        try
        {
            await using var factory = CreateFactory(dbPath);
            using var client = factory.CreateClient();

            var notFound = await client.GetAsync($"/orders/{Guid.NewGuid()}");
            Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);

            var badRequest = await client.PostAsJsonAsync("/orders", new CreateOrderRequest(Guid.Empty, []));
            Assert.Equal(HttpStatusCode.BadRequest, badRequest.StatusCode);
        }
        finally { CleanupDb(dbPath); }
    }
}
