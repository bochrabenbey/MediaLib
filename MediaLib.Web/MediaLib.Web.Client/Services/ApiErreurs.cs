using System.Net;
using System.Net.Http.Json;

namespace MediaLib.Web.Client.Services;

public record ApiProblem(string? Title, string? Detail, int? Status, Dictionary<string, string[]>? Errors);

public static class ApiErreurs
{
    /// <summary>Transforme une réponse d'erreur de l'API en message lisible.</summary>
    public static async Task<string> LireErreurAsync(this HttpResponseMessage rep)
    {
        if (rep.StatusCode == (HttpStatusCode)429)
            return "Trop de tentatives. Réessayez dans une minute.";

        try
        {
            var p = await rep.Content.ReadFromJsonAsync<ApiProblem>();
            if (p?.Errors is { Count: > 0 })
                return string.Join(" ", p.Errors.SelectMany(e => e.Value));
            if (!string.IsNullOrWhiteSpace(p?.Detail)) return p.Detail;
            if (!string.IsNullOrWhiteSpace(p?.Title)) return p.Title;
        }
        catch { /* corps vide ou non JSON */ }

        return $"Erreur {(int)rep.StatusCode}.";
    }
}