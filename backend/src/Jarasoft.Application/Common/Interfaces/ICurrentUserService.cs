namespace Jarasoft.Application.Common.Interfaces;

/// <summary>
/// Identidad del usuario que ejecuta la operación (usada para auditoría).
/// La implementación vive en la API (lee el usuario autenticado del token JWT).
/// </summary>
public interface ICurrentUserService
{
    string? UserId { get; }
    string? UserName { get; }
}
