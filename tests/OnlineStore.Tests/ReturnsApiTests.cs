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

public sealed class ReturnsApiTests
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
        Path.Combine(Path.GetTempPath(), $"onlinestore-returns-{Guid.NewGuid():N}.db");

    private static void CleanupDb(string dbPath)
    {
        SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-shm", "-wal" })
        {
            var path = dbPath + suffix;
            if (File.Exists(path)) File.Delete(path);
        }
    }

    private static async Task<Guid> CreateAndPayOrderAsync(HttpClient client)
    {
        var createOrder = await client.PostAsJsonAsync("/orders", new CreateOrderRequest(
            Guid.NewGuid(),
            [new CreateOrderItemRequest("Mechanical Keyboard", 2499m, 1)]));
        createOrder.EnsureSuccessStatusCode();
        var order = (await createOrder.Content.ReadFromJsonAsync<OrderResponse>())!;

        var pay = await client.PostAsync($"/orders/{order.Id}/pay", null);
        pay.EnsureSuccessStatusCode();
        return order.Id;
    }

    [Fact]
    public async Task CreateAddItemsApprove_PersistsAcrossRestart_AndBlocksRepeatDecision()
    {
        var dbPath = CreateTempDbPath();
        var notifications = new InMemoryNotificationService();
        Guid returnId;

        try
        {
            await using (var firstInstance = CreateFactory(dbPath, notifications))
            using (var client = firstInstance.CreateClient())
            {
                var orderId = await CreateAndPayOrderAsync(client);

                // Create empty return request
                var createResp = await client.PostAsJsonAsync("/returns", new CreateReturnRequestDto(orderId, "Key switch fault"));
                Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
                var created = (await createResp.Content.ReadFromJsonAsync<ReturnRequestResponse>())!;
                returnId = created.Id;

                // Approving without items -> 400 Bad Request
                var emptyApprove = await client.PostAsJsonAsync($"/returns/{returnId}/approve", new ResolveReturnRequestDto("Try empty"));
                Assert.Equal(HttpStatusCode.BadRequest, emptyApprove.StatusCode);

                // Add item -> 200 OK
                var addItem = await client.PostAsJsonAsync($"/returns/{returnId}/items", new AddReturnItemRequestDto("Mechanical Keyboard", 2499m, 1));
                Assert.Equal(HttpStatusCode.OK, addItem.StatusCode);

                // Approve with items -> 200 OK
                var approve = await client.PostAsJsonAsync($"/returns/{returnId}/approve", new ResolveReturnRequestDto("Confirmed defect"));
                Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
                var approved = (await approve.Content.ReadFromJsonAsync<ReturnRequestResponse>())!;
                Assert.Equal("Approved", approved.Status);
                Assert.Equal(2499m, approved.RefundTotal);
                Assert.Contains(notifications.Messages, m => m.Contains(returnId.ToString()));
            }

            // Restart API against the same SQLite database
            await using (var secondInstance = CreateFactory(dbPath))
            using (var client2 = secondInstance.CreateClient())
            {
                var fetched = await client2.GetFromJsonAsync<ReturnRequestResponse>($"/returns/{returnId}");
                Assert.NotNull(fetched);
                Assert.Equal("Approved", fetched!.Status);
                Assert.Single(fetched.Items);
                Assert.Equal(2499m, fetched.RefundTotal);

                // Filter by status
                var approvedList = await client2.GetFromJsonAsync<List<ReturnRequestResponse>>("/returns?status=Approved");
                Assert.NotNull(approvedList);
                Assert.Single(approvedList!);

                // Finalized return cannot be approved or rejected again -> 409 Conflict
                var repeatApprove = await client2.PostAsJsonAsync($"/returns/{returnId}/approve", new ResolveReturnRequestDto("Again"));
                Assert.Equal(HttpStatusCode.Conflict, repeatApprove.StatusCode);

                var rejectAfterApprove = await client2.PostAsJsonAsync($"/returns/{returnId}/reject", new ResolveReturnRequestDto("Reject"));
                Assert.Equal(HttpStatusCode.Conflict, rejectAfterApprove.StatusCode);
            }
        }
        finally { CleanupDb(dbPath); }
    }

    [Fact]
    public async Task CreateReturn_ForUnpaidOrMissingOrder_ReturnsExpectedErrors()
    {
        var dbPath = CreateTempDbPath();
        try
        {
            await using var factory = CreateFactory(dbPath);
            using var client = factory.CreateClient();

            // Missing order -> 404 Not Found
            var missingOrderResp = await client.PostAsJsonAsync("/returns", new CreateReturnRequestDto(Guid.NewGuid(), "Missing"));
            Assert.Equal(HttpStatusCode.NotFound, missingOrderResp.StatusCode);

            // Unpaid order -> 409 Conflict
            var unpaidResp = await client.PostAsJsonAsync("/orders", new CreateOrderRequest(
                Guid.NewGuid(),
                [new CreateOrderItemRequest("Mouse", 500m, 1)]));
            var unpaidOrder = (await unpaidResp.Content.ReadFromJsonAsync<OrderResponse>())!;

            var conflictResp = await client.PostAsJsonAsync("/returns", new CreateReturnRequestDto(unpaidOrder.Id, "Unpaid order"));
            Assert.Equal(HttpStatusCode.Conflict, conflictResp.StatusCode);

            // Missing return -> 404 Not Found
            var missingReturn = await client.GetAsync($"/returns/{Guid.NewGuid()}");
            Assert.Equal(HttpStatusCode.NotFound, missingReturn.StatusCode);
        }
        finally { CleanupDb(dbPath); }
    }

    [Fact]
    public async Task RejectPendingReturn_Succeeds_AndBlocksAddingItems()
    {
        var dbPath = CreateTempDbPath();
        try
        {
            await using var factory = CreateFactory(dbPath);
            using var client = factory.CreateClient();
            var orderId = await CreateAndPayOrderAsync(client);

            var createResp = await client.PostAsJsonAsync("/returns", new CreateReturnRequestDto(
                orderId,
                "Late return",
                [new CreateReturnItemDto("Mechanical Keyboard", 2499m, 1)]));
            Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
            var created = (await createResp.Content.ReadFromJsonAsync<ReturnRequestResponse>())!;

            var rejectResp = await client.PostAsJsonAsync($"/returns/{created.Id}/reject", new ResolveReturnRequestDto("Past 14 days"));
            Assert.Equal(HttpStatusCode.OK, rejectResp.StatusCode);
            var rejected = (await rejectResp.Content.ReadFromJsonAsync<ReturnRequestResponse>())!;
            Assert.Equal("Rejected", rejected.Status);

            var addAfterReject = await client.PostAsJsonAsync($"/returns/{created.Id}/items", new AddReturnItemRequestDto("Cable", 299m, 1));
            Assert.Equal(HttpStatusCode.Conflict, addAfterReject.StatusCode);
        }
        finally { CleanupDb(dbPath); }
    }
}
