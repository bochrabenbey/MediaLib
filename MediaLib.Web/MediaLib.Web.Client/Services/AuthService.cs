using System.Net;
using System.Net.Http.Json;
using MediaLib.Shared.Dtos;

namespace MediaLib.Web.Client.Services;

public class AuthService(IHttpClientFactory factory, TokenStore store)
{
    private readonly SemaphoreSlim _verrou = new(1, 1);

    /// <summary>Levé à chaque connexion / déconnexion pour que le provider notifie Blazor.</summary>
    public event Action? EtatChange;

    // Client SANS handler Bearer (évite toute boucle lors du refresh)
    private HttpClient Api => factory.CreateClient("AuthApi");

    public async Task<(bool Ok, string? Erreur)> ConnexionAsync(ConnexionDto dto)
    {
        try
        {
            var rep = await Api.PostAsJsonAsync("api/auth/connexion", dto);
            if (!rep.IsSuccessStatusCode)
                return (false, await rep.LireErreurAsync());

            var t = await rep.Content.ReadFromJsonAsync<TokenDto>();
            await store.SauverAsync(t!);
            EtatChange?.Invoke();
            return (true, null);
        }
        catch (HttpRequestException)
        {
            return (false, "Impossible de joindre l'API. Est-elle démarrée ?");
        }
    }

    public async Task DeconnexionAsync()
    {
        var refresh = await store.LireRefreshAsync();
        if (!string.IsNullOrEmpty(refresh))
        {
            try { await Api.PostAsJsonAsync("api/auth/deconnexion", new RefreshDto { RefreshToken = refresh }); }
            catch (HttpRequestException) { /* on déconnecte quand même localement */ }
        }
        await DeconnexionLocaleAsync();
    }

    public async Task DeconnexionLocaleAsync()
    {
        await store.EffacerAsync();
        EtatChange?.Invoke();
    }

    /// <summary>
    /// Renvoie un access token valide : celui en mémoire s'il l'est encore,
    /// sinon un nouveau obtenu avec le refresh token. Null si non connecté.
    /// </summary>
    public async Task<string?> GetAccessTokenAsync()
    {
        var sessionExpiree = false;

        await _verrou.WaitAsync();   // un seul refresh à la fois (rotation des jetons)
        try
        {
            if (store.AccessToken is not null && store.Expiration > DateTime.UtcNow.AddSeconds(30))
                return store.AccessToken;

            var refresh = await store.LireRefreshAsync();
            if (string.IsNullOrEmpty(refresh))
                return null;

            var rep = await Api.PostAsJsonAsync("api/auth/refresh", new RefreshDto { RefreshToken = refresh });

            if (rep.IsSuccessStatusCode)
            {
                var t = await rep.Content.ReadFromJsonAsync<TokenDto>();
                await store.SauverAsync(t!);
                return t!.AccessToken;
            }

            // Refresh refusé (expiré, révoqué, compte désactivé) : déconnexion propre
            if (rep.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                await store.EffacerAsync();
                sessionExpiree = true;
            }
            return null;
        }
        catch (HttpRequestException)
        {
            return null;   // API injoignable : on garde la session
        }
        finally
        {
            _verrou.Release();
            if (sessionExpiree) EtatChange?.Invoke();
        }
    }
}