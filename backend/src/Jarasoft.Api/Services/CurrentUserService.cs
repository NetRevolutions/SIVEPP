using System.Security.Claims;
using Jarasoft.Application.Common.Interfaces;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Jarasoft.Api.Services;

/// <summary>Obtiene el usuario autenticado desde el HttpContext (claims del JWT).</summary>
public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    private bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    public string? UserId => IsAuthenticated ? User!.FindFirstValue(JwtRegisteredClaimNames.Sub) : null;

    /// <summary>Correo del usuario (NameClaimType = email), usado como identificador de auditoría.</summary>
    public string? UserName => IsAuthenticated ? User!.Identity!.Name : null;
}
