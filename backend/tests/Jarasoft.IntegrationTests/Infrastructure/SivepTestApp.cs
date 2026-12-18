extern alias OrderServiceHost;

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Jarasoft.Application.Auth;
using Jarasoft.Application.Common.Models;
using Jarasoft.Application.Orders;
using Jarasoft.Application.Products;
using Jarasoft.Infrastructure.OrderProcessing;
using Jarasoft.Infrastructure.Persistence;
using Jarasoft.Infrastructure.Persistence.Interceptors;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using OrderServiceHost::Jarasoft.OrderService.Catalog;
using OrderServiceProgram = OrderServiceHost::Program;

namespace Jarasoft.IntegrationTests.Infrastructure;

/// <summary>
/// Levanta en memoria los DOS hosts reales: la API principal y el servicio interno.
/// La API se comunica con el servicio interno por HTTP (TestServer), con API key real,
/// y ambos comparten una base SQLite en memoria inicializada con los datos semilla.
/// </summary>
public sealed class SivepTestApp : IAsyncLifetime
{
    public const string InternalApiKey = "TEST-sivepp-internal-api-key-0123456789";
    public const string AdminEmail = "admin@test.pe";
    public const string OperatorEmail = "operador@test.pe";
    public const string Password = "Test#2026pass";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly Dictionary<string, string> _tokens = [];

    public WebApplicationFactory<OrderServiceProgram> OrderService { get; private set; } = null!;
    public WebApplicationFactory<Program> Api { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();

        OrderService = new WebApplicationFactory<OrderServiceProgram>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Serilog:MinimumLevel:Default", "Warning");
            builder.UseSetting("InternalApi:ApiKey", InternalApiKey);
            builder.UseSetting("ConnectionStrings:CatalogDb", "Data Source=no-usado");
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IProductCatalogReader>(new SqliteCatalogReader(_connection)));
        });

        Api = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Serilog:MinimumLevel:Default", "Warning");
            builder.UseSetting("ConnectionStrings:SivepDb", "Data Source=no-usado");
            builder.UseSetting("Database:InitializeOnStartup", "true");
            builder.UseSetting("Jwt:SigningKey", "TEST-sivepp-signing-key-0123456789-abcdef");
            builder.UseSetting("OrderService:BaseUrl", "http://order-service");
            builder.UseSetting("OrderService:ApiKey", InternalApiKey);
            builder.UseSetting("Seed:Admin:Email", AdminEmail);
            builder.UseSetting("Seed:Admin:Password", Password);
            builder.UseSetting("Seed:Admin:FullName", "Admin Test");
            builder.UseSetting("Seed:Operator:Email", OperatorEmail);
            builder.UseSetting("Seed:Operator:Password", Password);
            builder.UseSetting("Seed:Operator:FullName", "Operador Test");

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.AddDbContext<AppDbContext>((sp, options) => options
                    .UseSqlite(_connection)
                    .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>())
                    .ReplaceService<IModelCustomizer, SqliteModelCustomizer>());

                // La API llama al servicio interno real (en memoria) a través de HTTP.
                services.AddHttpClient<Jarasoft.Application.Orders.IOrderProcessingClient, OrderProcessingHttpClient>()
                    .ConfigurePrimaryHttpMessageHandler(() => OrderService.Server.CreateHandler());
                services.AddHttpClient(OrderServiceHealthCheck.HttpClientName)
                    .ConfigurePrimaryHttpMessageHandler(() => OrderService.Server.CreateHandler());
            });
        });

        // Fuerza el arranque (y con él la creación del esquema y la semilla).
        _ = Api.Server;
    }

    public async Task<HttpClient> CreateClientAsync(string? email = null)
    {
        var client = Api.CreateClient();
        if (email is null)
        {
            return client;
        }

        if (!_tokens.TryGetValue(email, out var token))
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
            response.EnsureSuccessStatusCode();
            token = (await response.Content.ReadFromJsonAsync<LoginResponse>(Json))!.AccessToken;
            _tokens[email] = token;
        }

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<ProductDto> FindProductAsync(HttpClient client, string nameStartsWith)
    {
        var page = await client.GetFromJsonAsync<PagedResult<ProductDto>>(
            $"/api/products?pageSize=100&search={Uri.EscapeDataString(nameStartsWith)}", Json);
        return page!.Items.Single(p => p.Name.StartsWith(nameStartsWith, StringComparison.Ordinal));
    }

    public async Task DisposeAsync()
    {
        await Api.DisposeAsync();
        await OrderService.DisposeAsync();
        await _connection.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class SivepCollection : ICollectionFixture<SivepTestApp>
{
    public const string Name = "SIVEPP";
}
