namespace Jarasoft.Infrastructure.Persistence.Seed;

/// <summary>
/// Credenciales de los usuarios de prueba. Se leen de configuración
/// (appsettings.Development.json / variables de entorno), nunca del código.
/// </summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public SeedUser Admin { get; init; } = new();
    public SeedUser Operator { get; init; } = new();
}

public sealed class SeedUser
{
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
}
