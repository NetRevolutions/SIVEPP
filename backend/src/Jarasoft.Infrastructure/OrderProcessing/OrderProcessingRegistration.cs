using Jarasoft.Application.Orders;
using Jarasoft.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

namespace Jarasoft.Infrastructure.OrderProcessing;

internal static class OrderProcessingRegistration
{
    public static IServiceCollection AddOrderProcessingClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OrderServiceOptions>()
            .Bind(configuration.GetSection(OrderServiceOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddTransient<CorrelationIdDelegatingHandler>();

        services.AddHttpClient<IOrderProcessingClient, OrderProcessingHttpClient>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<OrderServiceOptions>>().Value;
                client.BaseAddress = new Uri(options.BaseUrl);
                client.DefaultRequestHeaders.Add(InternalApi.ApiKeyHeader, options.ApiKey);
            })
            .AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
            // Reintentar es seguro: el procesamiento solo valida y calcula, no modifica datos (idempotente).
            .AddStandardResilienceHandler(options =>
            {
                // Fallar rápido: el usuario está esperando en pantalla. Con el servicio caído la respuesta
                // 503 llega en pocos segundos y, tras varios fallos, el circuit breaker responde al instante.
                options.Retry.MaxRetryAttempts = 1;
                options.Retry.Delay = TimeSpan.FromMilliseconds(300);
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(8);
                options.CircuitBreaker.MinimumThroughput = 5;
                options.CircuitBreaker.FailureRatio = 0.5;
                options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(15);
            });

        services.AddHttpClient(OrderServiceHealthCheck.HttpClientName, (sp, client) =>
        {
            client.BaseAddress = new Uri(sp.GetRequiredService<IOptions<OrderServiceOptions>>().Value.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(3);
        });

        return services;
    }
}
