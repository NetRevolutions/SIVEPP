using Jarasoft.Application.Auth;
using Jarasoft.Application.Common.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Jarasoft.Infrastructure.Identity;

public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    JwtTokenService tokenService,
    IValidator<LoginRequest> validator,
    ILogger<AuthService> logger) : IAuthService
{
    // Mismo mensaje si el correo no existe, la contraseña es incorrecta o la cuenta está bloqueada:
    // no revela qué correos están registrados. El motivo real queda en el log.
    private const string InvalidCredentials = "Correo o contraseña incorrectos. Tras varios intentos fallidos, el acceso se bloquea por unos minutos.";

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            logger.LogWarning("Intento de login con correo inexistente");
            throw new AuthenticationFailedException(InvalidCredentials);
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            logger.LogWarning("Intento de login sobre cuenta bloqueada {UserId}", user.Id);
            throw new AuthenticationFailedException(InvalidCredentials);
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);
            logger.LogWarning("Contraseña incorrecta para {UserId}", user.Id);
            throw new AuthenticationFailedException(InvalidCredentials);
        }

        await userManager.ResetAccessFailedCountAsync(user);

        var roles = (await userManager.GetRolesAsync(user)).ToList();
        var (token, expiresAt) = tokenService.CreateToken(user, roles);

        logger.LogInformation("Login exitoso de {UserId} con roles {Roles}", user.Id, roles);
        return new LoginResponse(token, expiresAt, user.Email!, user.FullName, roles);
    }
}
