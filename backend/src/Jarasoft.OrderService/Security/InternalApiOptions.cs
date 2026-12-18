using System.ComponentModel.DataAnnotations;

namespace Jarasoft.OrderService.Security;

public sealed class InternalApiOptions
{
    public const string SectionName = "InternalApi";

    /// <summary>Clave compartida con la API principal (mínimo 32 caracteres).</summary>
    [Required, MinLength(32)]
    public string ApiKey { get; init; } = string.Empty;
}
