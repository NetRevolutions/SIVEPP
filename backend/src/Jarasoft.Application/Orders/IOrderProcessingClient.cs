using Jarasoft.Contracts.OrderProcessing;

namespace Jarasoft.Application.Orders;

/// <summary>
/// Puerto hacia el servicio interno de procesamiento de órdenes.
/// La implementación (HTTP) vive en Infrastructure; Application no sabe cómo se comunica.
/// </summary>
public interface IOrderProcessingClient
{
    Task<ProcessOrderResponse> ProcessAsync(ProcessOrderRequest request, CancellationToken cancellationToken = default);
}
