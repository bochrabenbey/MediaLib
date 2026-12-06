using System.Net.Http.Json;
using MediaLib.Shared.Dtos;

namespace MediaLib.Web.Client.Services;

public class MediaLibApi(HttpClient http)
{
    // ---------- Catalogue ----------

    public Task<ApiResult<PagedResult<LivreDto>>> ListerLivresAsync(
        string? recherche, int? categorieId, string? tri, int page, int taille = 9)
    {
        var q = new List<string> { $"page={page}", $"taille={taille}" };
        if (!string.IsNullOrWhiteSpace(recherche)) q.Add($"recherche={Uri.EscapeDataString(recherche.Trim())}");
        if (categorieId is int c) q.Add($"categorieId={c}");
        if (!string.IsNullOrWhiteSpace(tri)) q.Add($"tri={tri}");
        return GetAsync<PagedResult<LivreDto>>("api/livres?" + string.Join("&", q));
    }

    public Task<ApiResult<LivreDto>> GetLivreAsync(int id) => GetAsync<LivreDto>($"api/livres/{id}");

    public Task<ApiResult<List<CategorieDto>>> ListerCategoriesAsync() =>
        GetAsync<List<CategorieDto>>("api/categories");

    // ---------- Emprunts ----------

    public Task<ApiResult<EmpruntDto>> EmprunterAsync(int livreId) =>
        SendAsync<EmpruntDto>(() => http.PostAsJsonAsync("api/emprunts", new CreerEmpruntDto { LivreId = livreId }));

    public Task<ApiResult<List<EmpruntDto>>> MesEmpruntsAsync() =>
        GetAsync<List<EmpruntDto>>("api/emprunts/moi");

    // ---------- Compte ----------

    public Task<ApiResult<ProfilDto>> InscriptionAsync(InscriptionDto dto) =>
        SendAsync<ProfilDto>(() => http.PostAsJsonAsync("api/auth/inscription", dto));

    public Task<ApiResult<ProfilDto>> MoiAsync() => GetAsync<ProfilDto>("api/auth/moi");

    public Task<ApiResult<ProfilDto>> ModifierProfilAsync(ModifierProfilDto dto) =>
        SendAsync<ProfilDto>(() => http.PutAsJsonAsync("api/auth/moi", dto));

    // ---------- Gestion : livres ----------

    public Task<ApiResult<LivreDto>> CreerLivreAsync(LivreEditDto dto) =>
        SendAsync<LivreDto>(() => http.PostAsJsonAsync("api/livres", dto));

    public Task<ApiResult<LivreDto>> ModifierLivreAsync(int id, LivreEditDto dto) =>
        SendAsync<LivreDto>(() => http.PutAsJsonAsync($"api/livres/{id}", dto));

    public Task<ApiResult<bool>> SupprimerLivreAsync(int id) =>
        SendSansCorpsAsync(() => http.DeleteAsync($"api/livres/{id}"));

    // ---------- Gestion : auteurs ----------

    public Task<ApiResult<List<AuteurDto>>> ListerAuteursAsync() =>
        GetAsync<List<AuteurDto>>("api/auteurs");

    public Task<ApiResult<AuteurDto>> CreerAuteurAsync(AuteurEditDto dto) =>
        SendAsync<AuteurDto>(() => http.PostAsJsonAsync("api/auteurs", dto));

    public Task<ApiResult<AuteurDto>> ModifierAuteurAsync(int id, AuteurEditDto dto) =>
        SendAsync<AuteurDto>(() => http.PutAsJsonAsync($"api/auteurs/{id}", dto));

    public Task<ApiResult<bool>> SupprimerAuteurAsync(int id) =>
        SendSansCorpsAsync(() => http.DeleteAsync($"api/auteurs/{id}"));

    // ---------- Gestion : catégories ----------

    public Task<ApiResult<CategorieDto>> CreerCategorieAsync(CategorieEditDto dto) =>
        SendAsync<CategorieDto>(() => http.PostAsJsonAsync("api/categories", dto));

    public Task<ApiResult<CategorieDto>> ModifierCategorieAsync(int id, CategorieEditDto dto) =>
        SendAsync<CategorieDto>(() => http.PutAsJsonAsync($"api/categories/{id}", dto));

    public Task<ApiResult<bool>> SupprimerCategorieAsync(int id) =>
        SendSansCorpsAsync(() => http.DeleteAsync($"api/categories/{id}"));

    // ---------- Suivi des emprunts ----------

    public Task<ApiResult<PagedResult<EmpruntDto>>> ListerEmpruntsAsync(bool enRetard, int page, int taille = 15) =>
        GetAsync<PagedResult<EmpruntDto>>(
            $"api/emprunts?page={page}&taille={taille}" + (enRetard ? "&enRetard=true" : ""));

    public Task<ApiResult<EmpruntDto>> RetournerAsync(int id) =>
        SendAsync<EmpruntDto>(() => http.PostAsync($"api/emprunts/{id}/retour", null));

    // ---------- Administration ----------

    public Task<ApiResult<PagedResult<UtilisateurAdminDto>>> ListerUtilisateursAsync(
        string? recherche, int page, int taille = 15)
    {
        var url = $"api/utilisateurs?page={page}&taille={taille}";
        if (!string.IsNullOrWhiteSpace(recherche))
            url += $"&recherche={Uri.EscapeDataString(recherche.Trim())}";
        return GetAsync<PagedResult<UtilisateurAdminDto>>(url);
    }

    public Task<ApiResult<UtilisateurAdminDto>> ChangerRoleAsync(string id, string role) =>
        SendAsync<UtilisateurAdminDto>(() =>
            http.PutAsJsonAsync($"api/utilisateurs/{id}/role", new ModifierRoleDto { Role = role }));

    public Task<ApiResult<UtilisateurAdminDto>> ActiverAsync(string id) =>
        SendAsync<UtilisateurAdminDto>(() => http.PostAsync($"api/utilisateurs/{id}/activer", null));

    public Task<ApiResult<UtilisateurAdminDto>> DesactiverAsync(string id) =>
        SendAsync<UtilisateurAdminDto>(() => http.PostAsync($"api/utilisateurs/{id}/desactiver", null));

    // ---------- Outils ----------

    private Task<ApiResult<T>> GetAsync<T>(string url) => SendAsync<T>(() => http.GetAsync(url));

    private async Task<ApiResult<T>> SendAsync<T>(Func<Task<HttpResponseMessage>> envoi)
    {
        try
        {
            var rep = await envoi();
            if (!rep.IsSuccessStatusCode)
                return new ApiResult<T>(default, await rep.LireErreurAsync());

            var valeur = await rep.Content.ReadFromJsonAsync<T>();
            return new ApiResult<T>(valeur, null);
        }
        catch (HttpRequestException)
        {
            return new ApiResult<T>(default, "Impossible de joindre l'API. Est-elle démarrée ?");
        }
    }

    private async Task<ApiResult<bool>> SendSansCorpsAsync(Func<Task<HttpResponseMessage>> envoi)
    {
        try
        {
            var rep = await envoi();
            return rep.IsSuccessStatusCode
                ? new ApiResult<bool>(true, null)
                : new ApiResult<bool>(false, await rep.LireErreurAsync());
        }
        catch (HttpRequestException)
        {
            return new ApiResult<bool>(false, "Impossible de joindre l'API. Est-elle démarrée ?");
        }
    }
}