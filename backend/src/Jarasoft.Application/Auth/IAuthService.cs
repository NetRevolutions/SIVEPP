namespace Jarasoft.Application.Auth;

/// <summary>
/// Autenticación del usuario final. Se implementa en Infrastructure porque depende de
/// ASP.NET Core Identity y de la emisión de tokens JWT.
/// </summary>
public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}
