using System.Net;
using System.Net.Http.Json;
using Jarasoft.Application.Common.Exceptions;
using Jarasoft.Application.Orders;
using Jarasoft.Contracts;
using Jarasoft.Contracts.OrderProcessing;
using Microsoft.Extensions.Logging;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Jarasoft.Infrastructure.OrderProcessing;

/// <summary>
/// Cliente HTTP real hacia Jarasoft.OrderService. La API key y la URL base se configuran al registrarlo;
/// los reintentos, timeouts y circuit breaker los aporta el pipeline de resiliencia.
/// </summary>
public sealed class OrderProcessingHttpClient(HttpClient httpClient, ILogger<OrderProcessingHttpClient> logger)
    : IOrderProcessingClient
{
    private const string Unavailable = "El servicio de procesamiento de órdenes no está disponible. Inténtalo en unos momentos.";

    public async Task<ProcessOrderResponse> ProcessAsync(ProcessOrderRequest request, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response;
        try
        {
            response = await httpClient.PostAsJsonAsync(InternalApi.Routes.ProcessOrder, request, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TimeoutRejectedException or BrokenCircuitException
                                       || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogError(ex, "No se pudo contactar al servicio interno de órdenes");
            throw new ExternalServiceUnavailableException(Unavailable, ex);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                logger.LogError("El servicio interno rechazó la API key: revisar OrderService:ApiKey");
                throw new ExternalServiceUnavailableException(Unavailable);
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogError("El servicio interno respondió {StatusCode}", (int)response.StatusCode);
                throw new ExternalServiceUnavailableException(Unavailable);
            }

            return await response.Content.ReadFromJsonAsync<ProcessOrderResponse>(cancellationToken)
                ?? throw new ExternalServiceUnavailableException("El servicio interno devolvió una respuesta vacía.");
        }
    }
}
