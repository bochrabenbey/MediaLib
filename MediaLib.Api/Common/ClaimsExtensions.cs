using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace MediaLib.Api.Common;

public static class ClaimsExtensions
{
    /// <summary>Id de l'utilisateur connecté (claim "sub" du JWT).</summary>
    public static string? GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(JwtRegisteredClaimNames.Sub);
}
