using System.ComponentModel.DataAnnotations;

namespace Jarasoft.Infrastructure.Identity;

/// <summary>
/// Configuración del emisor de tokens. La clave de firma se lee de configuración
/// (appsettings.Development.json en local; variable de entorno Jwt__SigningKey en otros ambientes).
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    /// <summary>Clave HMAC-SHA256; mínimo 32 caracteres (256 bits).</summary>
    [Required, MinLength(32)]
    public string SigningKey { get; init; } = string.Empty;

    [Range(5, 1440)]
    public int ExpirationMinutes { get; init; } = 60;
}
