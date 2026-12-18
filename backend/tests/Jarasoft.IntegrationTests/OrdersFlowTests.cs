using System.Net;
using System.Net.Http.Json;
using Jarasoft.Application.Orders;
using Jarasoft.Contracts;
using Jarasoft.Contracts.OrderProcessing;
using Jarasoft.IntegrationTests.Infrastructure;

namespace Jarasoft.IntegrationTests;

/// <summary>
/// Flujo principal de punta a punta: API principal → HTTP → servicio interno → API → base de datos.
/// </summary>
[Collection(SivepCollection.Name)]
public sealed class OrdersFlowTests(SivepTestApp app)
{
    [Fact]
    public async Task CreateOrder_CalculatesTotalInBackend_IgnoresClientTotal_AndDecreasesStock()
    {
        var client = await app.CreateClientAsync(SivepTestApp.OperatorEmail);
        var kiwicha = await SivepTestApp.FindProductAsync(client, "Kiwicha");
        var chicha = await SivepTestApp.FindProductAsync(client, "Chicha morada");

        // El cliente intenta imponer un total: debe ser ignorado.
        var payload = new { items = new[] { new { productId = kiwicha.Id, quantity = 2 }, new { productId = chicha.Id, quantity = 1 } }, total = 1.00m };
        var response = await client.PostAsJsonAsync("/api/orders", payload);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<OrderDetailDto>(SivepTestApp.Json);
        var expectedTotal = kiwicha.Price * 2 + chicha.Price;
        Assert.Equal(expectedTotal, order!.Total);
        Assert.Equal(2, order.Items.Count);
        Assert.Equal(SivepTestApp.OperatorEmail, order.CreatedBy);

        var kiwichaAfter = await SivepTestApp.FindProductAsync(client, "Kiwicha");
        Assert.Equal(kiwicha.Stock - 2, kiwichaAfter.Stock);

        var detail = await client.GetFromJsonAsync<OrderDetailDto>($"/api/orders/{order.Id}", SivepTestApp.Json);
        Assert.Equal(expectedTotal, detail!.Total);
        Assert.Contains(detail.Items, i => i.ProductId == kiwicha.Id && i.Quantity == 2 && i.Subtotal == kiwicha.Price * 2);
    }

    [Fact]
    public async Task CreateOrder_WithInsufficientStock_Returns422AndDoesNotChangeStock()
    {
        var client = await app.CreateClientAsync(SivepTestApp.OperatorEmail);
        var pisco = await SivepTestApp.FindProductAsync(client, "Pisco");

        var response = await client.PostAsJsonAsync("/api/orders",
            new CreateOrderRequest([new CreateOrderItemRequest(pisco.Id, pisco.Stock + 1)]));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal([OrderValidationCodes.InsufficientStock], await response.ReadErrorCodesAsync());
        Assert.Equal(pisco.Stock, (await SivepTestApp.FindProductAsync(client, "Pisco")).Stock);
    }

    [Fact]
    public async Task CreateOrder_WithoutItems_Returns422()
    {
        var client = await app.CreateClientAsync(SivepTestApp.OperatorEmail);

        var response = await client.PostAsJsonAsync("/api/orders", new CreateOrderRequest([]));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal([OrderValidationCodes.EmptyOrder], await response.ReadErrorCodesAsync());
    }

    [Fact]
    public async Task CreateOrder_WithZeroQuantity_Returns422()
    {
        var client = await app.CreateClientAsync(SivepTestApp.OperatorEmail);
        var cafe = await SivepTestApp.FindProductAsync(client, "Café orgánico");

        var response = await client.PostAsJsonAsync("/api/orders",
            new CreateOrderRequest([new CreateOrderItemRequest(cafe.Id, 0)]));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal([OrderValidationCodes.InvalidQuantity], await response.ReadErrorCodesAsync());
    }

    [Fact]
    public async Task OrderHistory_ReturnsPagedOrders()
    {
        var client = await app.CreateClientAsync(SivepTestApp.AdminEmail);
        var maiz = await SivepTestApp.FindProductAsync(client, "Maíz morado");
        await client.PostAsJsonAsync("/api/orders", new CreateOrderRequest([new CreateOrderItemRequest(maiz.Id, 1)]));

        var response = await client.GetAsync("/api/orders?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.ReadJsonAsync();
        Assert.True(page.GetProperty("totalCount").GetInt32() >= 1);
        Assert.Equal("Registered", page.GetProperty("items")[0].GetProperty("status").GetString());
    }

    [Fact]
    public async Task Api_PropagatesCorrelationId()
    {
        var client = await app.CreateClientAsync(SivepTestApp.OperatorEmail);
        client.DefaultRequestHeaders.Add(InternalApi.CorrelationIdHeader, "test-correlation-123");

        var response = await client.GetAsync("/api/orders");

        Assert.Equal("test-correlation-123", response.Headers.GetValues(InternalApi.CorrelationIdHeader).Single());
    }

    [Fact]
    public async Task InternalService_WithoutApiKey_Returns401()
    {
        var client = app.OrderService.CreateClient();

        var response = await client.PostAsJsonAsync(InternalApi.Routes.ProcessOrder,
            new ProcessOrderRequest([new ProcessOrderItem(1, 1)]));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task InternalService_WithApiKey_ProcessesOrder()
    {
        var client = app.OrderService.CreateClient();
        client.DefaultRequestHeaders.Add(InternalApi.ApiKeyHeader, SivepTestApp.InternalApiKey);

        var response = await client.PostAsJsonAsync(InternalApi.Routes.ProcessOrder,
            new ProcessOrderRequest([new ProcessOrderItem(1, 1)]));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ProcessOrderResponse>(SivepTestApp.Json);
        Assert.True(result!.IsValid);
    }
}
