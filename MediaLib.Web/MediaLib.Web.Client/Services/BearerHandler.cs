using System.Net;
using System.Net.Http.Headers;

namespace MediaLib.Web.Client.Services;

/// <summary>Ajoute le JWT à chaque appel de l'API (et le rafraîchit si besoin).</summary>
public class BearerHandler(AuthService auth) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken ct)
    {
        var token = await auth.GetAccessTokenAsync();
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var reponse = await base.SendAsync(request, ct);

        // Jeton rejeté malgré tout (compte désactivé, clé changée...) : déconnexion propre
        if (token is not null && reponse.StatusCode == HttpStatusCode.Unauthorized)
            await auth.DeconnexionLocaleAsync();

        return reponse;
    }
}
