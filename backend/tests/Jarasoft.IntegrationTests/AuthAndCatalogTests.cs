using System.Net;
using System.Net.Http.Json;
using Jarasoft.Application.Auth;
using Jarasoft.Application.Categories;
using Jarasoft.Application.Common.Models;
using Jarasoft.Application.Products;
using Jarasoft.IntegrationTests.Infrastructure;

namespace Jarasoft.IntegrationTests;

[Collection(SivepCollection.Name)]
public sealed class AuthAndCatalogTests(SivepTestApp app)
{
    [Fact]
    public async Task Login_WithWrongPassword_Returns401WithGenericMessage()
    {
        var client = await app.CreateClientAsync();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(SivepTestApp.AdminEmail, "Incorrecta#1"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Correo o contraseña incorrectos.", (await response.ReadJsonAsync()).GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Products_WithoutToken_Returns401()
    {
        var client = await app.CreateClientAsync();

        var response = await client.GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateCategory_AsOperator_Returns403()
    {
        var client = await app.CreateClientAsync(SivepTestApp.OperatorEmail);

        var response = await client.PostAsJsonAsync("/api/categories", new SaveCategoryRequest("No permitida"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateCategory_AsAdmin_Returns201WithAuditData()
    {
        var client = await app.CreateClientAsync(SivepTestApp.AdminEmail);

        var response = await client.PostAsJsonAsync("/api/categories", new SaveCategoryRequest("Superalimentos"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CategoryDto>(SivepTestApp.Json);
        Assert.Equal(SivepTestApp.AdminEmail, created!.CreatedBy);
        Assert.True(created.IsActive);
    }

    [Fact]
    public async Task DeactivateCategory_WithActiveProducts_Returns422WithBusinessMessage()
    {
        var client = await app.CreateClientAsync(SivepTestApp.AdminEmail);
        var categories = await client.GetFromJsonAsync<List<CategoryDto>>("/api/categories", SivepTestApp.Json);
        var bebidas = categories!.Single(c => c.Name == "Bebidas");

        var response = await client.PatchAsync($"/api/categories/{bebidas.Id}/deactivate", null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("productos activos", (await response.ReadJsonAsync()).GetProperty("detail").GetString());
    }

    [Fact]
    public async Task CreateProduct_WithInvalidData_Returns400WithFieldErrors()
    {
        var client = await app.CreateClientAsync(SivepTestApp.AdminEmail);

        var response = await client.PostAsJsonAsync("/api/products", new SaveProductRequest("", null, -1m, -1, 0));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.ReadJsonAsync()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("Price", out _));
        Assert.True(errors.TryGetProperty("Name", out _));
    }

    [Fact]
    public async Task SearchProducts_FiltersByNameAndPaginates()
    {
        var client = await app.CreateClientAsync(SivepTestApp.OperatorEmail);

        var alpaca = await client.GetFromJsonAsync<PagedResult<ProductDto>>("/api/products?search=alpaca", SivepTestApp.Json);
        var paged = await client.GetFromJsonAsync<PagedResult<ProductDto>>("/api/products?isActive=true&page=2&pageSize=5", SivepTestApp.Json);

        Assert.Equal(2, alpaca!.TotalCount);
        Assert.All(alpaca.Items, p => Assert.Contains("alpaca", p.Name, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(2, paged!.Page);
        Assert.Equal(5, paged.Items.Count);
        Assert.All(paged.Items, p => Assert.True(p.IsActive));
    }
}
