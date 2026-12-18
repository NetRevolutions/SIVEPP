using Jarasoft.Contracts;
using Jarasoft.Contracts.OrderProcessing;
using Jarasoft.OrderService.Catalog;
using Jarasoft.OrderService.Health;
using Jarasoft.OrderService.Processing;
using Jarasoft.OrderService.Security;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Context;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "Jarasoft.OrderService"));

builder.Services.AddOptions<InternalApiOptions>()
    .Bind(builder.Configuration.GetSection(InternalApiOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton<IProductCatalogReader, SqlProductCatalogReader>();
builder.Services.AddScoped<OrderProcessor>();
builder.Services.AddScoped<ApiKeyEndpointFilter>();
builder.Services.AddProblemDetails();

builder.Services.AddHealthChecks().AddCheck<SqlConnectionHealthCheck>("catalog-db");

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SIVEPP - Servicio interno de órdenes",
        Version = "v1",
        Description = "Uso exclusivo de la API principal. Requiere el header " + InternalApi.ApiKeyHeader + "."
    });
    var apiKey = new OpenApiSecurityScheme
    {
        Name = InternalApi.ApiKeyHeader,
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "InternalApiKey" }
    };
    options.AddSecurityDefinition("InternalApiKey", apiKey);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { [apiKey] = [] });
});

var app = builder.Build();

// Correlación: reutiliza el id que envía la API principal para unir los logs de ambos servicios.
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers[InternalApi.CorrelationIdHeader].FirstOrDefault() ?? context.TraceIdentifier;
    context.TraceIdentifier = correlationId;
    context.Response.Headers[InternalApi.CorrelationIdHeader] = correlationId;
    using (LogContext.PushProperty("CorrelationId", correlationId))
    {
        await next(context);
    }
});

app.UseSerilogRequestLogging();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.DocumentTitle = "SIVEPP OrderService");
}

app.MapPost(InternalApi.Routes.ProcessOrder,
        async (ProcessOrderRequest request, OrderProcessor processor, CancellationToken ct) =>
            Results.Ok(await processor.ProcessAsync(request, ct)))
    .AddEndpointFilter<ApiKeyEndpointFilter>()
    .WithName("ProcessOrder")
    .WithSummary("Valida una orden y calcula subtotales y total con precios y stock vigentes.")
    .Produces<ProcessOrderResponse>()
    .ProducesProblem(StatusCodes.Status401Unauthorized)
    .WithOpenApi();

app.MapHealthChecks("/health");

await app.RunAsync();

// Expuesto para WebApplicationFactory en las pruebas de integración.
public partial class Program;
