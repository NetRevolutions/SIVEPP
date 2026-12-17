namespace Jarasoft.Application.Common.Security;

/// <summary>Roles del sistema.</summary>
public static class AppRoles
{
    /// <summary>Administra categorías y productos; registra y consulta órdenes.</summary>
    public const string Admin = "Admin";

    /// <summary>Consulta el catálogo; registra y consulta órdenes.</summary>
    public const string Operator = "Operator";

    public static readonly IReadOnlyList<string> All = [Admin, Operator];
}
