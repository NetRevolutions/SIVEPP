using System.ComponentModel.DataAnnotations;

namespace Jarasoft.Infrastructure.OrderProcessing;

/// <summary>Ubicación y credencial del servicio interno de procesamiento de órdenes.</summary>
public sealed class OrderServiceOptions
{
    public const string SectionName = "OrderService";

    [Required, Url]
    public string BaseUrl { get; init; } = string.Empty;

    /// <summary>Clave compartida; debe coincidir con InternalApi:ApiKey del servicio interno.</summary>
    [Required, MinLength(32)]
    public string ApiKey { get; init; } = string.Empty;
}
