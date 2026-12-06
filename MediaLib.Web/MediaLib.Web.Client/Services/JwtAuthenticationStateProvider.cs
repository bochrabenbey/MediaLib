using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace MediaLib.Web.Client.Services;

public class JwtAuthenticationStateProvider : AuthenticationStateProvider
{
    private static readonly AuthenticationState Anonyme =
        new(new ClaimsPrincipal(new ClaimsIdentity()));

    private readonly AuthService _auth;

    public JwtAuthenticationStateProvider(AuthService auth)
    {
        _auth = auth;
        _auth.EtatChange += () => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await _auth.GetAccessTokenAsync();
        if (token is null) return Anonyme;

        var identite = new ClaimsIdentity(
            JwtParser.LireClaims(token),
            authenticationType: "jwt",
            nameType: "name",     // même noms de claims que côté API
            roleType: "role");

        return new AuthenticationState(new ClaimsPrincipal(identite));
    }
}