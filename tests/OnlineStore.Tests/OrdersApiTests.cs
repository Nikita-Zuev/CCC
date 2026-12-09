using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OnlineStore.Api.Contracts;
using OnlineStore.Domain;
using Xunit;

namespace OnlineStore.Tests;

public sealed class OrdersApiTests
{
    private static WebApplicationFactory<Program> CreateFactory(InMemoryNotificationService? notifications = null)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            if (notifications is not null)
            {
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<INotificationService>();
                    services.AddSingleton<INotificationService>(notifications);
                });
            }
        });
    }

    [Fact]
    public async Task OpenApiDocument_IsAvailableInDevelopment()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/orders", body);
    }

    [Fact]
    public async Task CreateGetPayAndRepeatPay_FollowsRestSemantics()
    {
        var notifications = new InMemoryNotificationService();
        await using var factory = CreateFactory(notifications);
        using var client = factory.CreateClient();

        var createRequest = new CreateOrderRequest(
            Guid.NewGuid(),
            [new CreateOrderItemRequest("Keyboard", 2499m, 1), new CreateOrderItemRequest("Mouse", 500m, 2)]);

        var createResponse = await client.PostAsJsonAsync("/orders", createRequest);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(created);
        Assert.Equal("Created", created!.Status);
        Assert.Equal(3499m, created.Total);
        Assert.Equal($"/orders/{created.Id}", createResponse.Headers.Location?.OriginalString);

        var getResponse = await client.GetAsync($"/orders/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var payResponse = await client.PostAsync($"/orders/{created.Id}/pay", content: null);
        Assert.Equal(HttpStatusCode.OK, payResponse.StatusCode);
        var paid = await payResponse.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal("Paid", paid!.Status);
        Assert.Single(notifications.Messages);

        var repeatPayResponse = await client.PostAsync($"/orders/{created.Id}/pay", content: null);
        Assert.Equal(HttpStatusCode.Conflict, repeatPayResponse.StatusCode);
    }

    [Fact]
    public async Task GetMissingOrder_Returns404NotFound()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/orders/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateInvalidOrder_Returns400BadRequest()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var badRequest = new CreateOrderRequest(Guid.Empty, []);
        var response = await client.PostAsJsonAsync("/orders", badRequest);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetOrders_WithStatusFilter_ReturnsMatchingOrders()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var r1 = await client.PostAsJsonAsync("/orders", new CreateOrderRequest(Guid.NewGuid(), [new CreateOrderItemRequest("Book", 300m, 1)]));
        var o1 = (await r1.Content.ReadFromJsonAsync<OrderResponse>())!;
        await client.PostAsJsonAsync("/orders", new CreateOrderRequest(Guid.NewGuid(), [new CreateOrderItemRequest("Pen", 50m, 3)]));

        await client.PostAsync($"/orders/{o1.Id}/pay", null);

        var paidList = await client.GetFromJsonAsync<List<OrderResponse>>("/orders?status=Paid");
        var createdList = await client.GetFromJsonAsync<List<OrderResponse>>("/orders?status=Created");

        Assert.NotNull(paidList);
        Assert.Single(paidList!);
        Assert.Equal(o1.Id, paidList[0].Id);

        Assert.NotNull(createdList);
        Assert.Single(createdList!);
    }
}
