using Microsoft.JSInterop;
using MediaLib.Shared.Dtos;

namespace MediaLib.Web.Client.Services;

/// <summary>Access token en mémoire, refresh token dans localStorage.</summary>
public class TokenStore(IJSRuntime js)
{
    private const string CleRefresh = "medialib.refresh";

    public string? AccessToken { get; private set; }
    public DateTime Expiration { get; private set; }

    public async Task SauverAsync(TokenDto t)
    {
        AccessToken = t.AccessToken;
        Expiration = t.ExpirationAccessToken.ToUniversalTime();
        await js.InvokeVoidAsync("localStorage.setItem", CleRefresh, t.RefreshToken);
    }

    public ValueTask<string?> LireRefreshAsync() =>
        js.InvokeAsync<string?>("localStorage.getItem", CleRefresh);

    public async Task EffacerAsync()
    {
        AccessToken = null;
        Expiration = default;
        await js.InvokeVoidAsync("localStorage.removeItem", CleRefresh);
    }
}