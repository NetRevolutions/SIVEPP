using System.Security.Claims;
using Jarasoft.Application.Common.Interfaces;

namespace Jarasoft.Api.Services;

/// <summary>Obtiene el usuario autenticado desde el HttpContext (claims del JWT).</summary>
public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    public string? UserName => User?.Identity?.IsAuthenticated == true
        ? User.FindFirstValue(ClaimTypes.Email) ?? User.Identity.Name
        : null;
}
