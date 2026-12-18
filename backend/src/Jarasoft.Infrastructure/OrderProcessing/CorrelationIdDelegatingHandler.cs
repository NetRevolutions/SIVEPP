using Jarasoft.Contracts;
using Microsoft.AspNetCore.Http;

namespace Jarasoft.Infrastructure.OrderProcessing;

/// <summary>Propaga el id de correlación de la solicitud actual hacia el servicio interno.</summary>
public sealed class CorrelationIdDelegatingHandler(IHttpContextAccessor httpContextAccessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var correlationId = httpContextAccessor.HttpContext?.TraceIdentifier;
        if (!string.IsNullOrEmpty(correlationId))
        {
            request.Headers.TryAddWithoutValidation(InternalApi.CorrelationIdHeader, correlationId);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
