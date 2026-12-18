using System.Security.Cryptography;
using System.Text;
using Jarasoft.Contracts;
using Microsoft.Extensions.Options;

namespace Jarasoft.OrderService.Security;

/// <summary>
/// Restringe los endpoints internos: solo acepta llamadas que presenten la API key compartida.
/// La comparación es de tiempo constante para no filtrar información por timing.
/// </summary>
public sealed class ApiKeyEndpointFilter(IOptions<InternalApiOptions> options, ILogger<ApiKeyEndpointFilter> logger) : IEndpointFilter
{
    private readonly byte[] _expectedKey = Encoding.UTF8.GetBytes(options.Value.ApiKey);

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var provided = context.HttpContext.Request.Headers[InternalApi.ApiKeyHeader].ToString();

        if (string.IsNullOrEmpty(provided) ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(provided), _expectedKey))
        {
            logger.LogWarning("Llamada interna rechazada: API key ausente o inválida desde {RemoteIp}",
                context.HttpContext.Connection.RemoteIpAddress);
            return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                title: "No autorizado", detail: "API key interna ausente o inválida.");
        }

        return await next(context);
    }
}
