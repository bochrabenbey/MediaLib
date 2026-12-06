using System.Security.Claims;
using System.Text.Json;

namespace MediaLib.Web.Client.Services;

public static class JwtParser
{
    /// <summary>Extrait les claims du payload d'un JWT (sans vérifier la signature : c'est le rôle de l'API).</summary>
    public static IEnumerable<Claim> LireClaims(string jwt)
    {
        var payload = jwt.Split('.')[1];
        var dict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(DecoderBase64Url(payload))
                   ?? [];

        foreach (var (cle, valeur) in dict)
        {
            if (valeur.ValueKind == JsonValueKind.Array)
                foreach (var item in valeur.EnumerateArray())
                    yield return new Claim(cle, item.ToString());
            else
                yield return new Claim(cle, valeur.ToString());
        }
    }

    private static byte[] DecoderBase64Url(string s)
    {
        s = s.Replace('-', '+').Replace('_', '/');
        s = (s.Length % 4) switch { 2 => s + "==", 3 => s + "=", _ => s };
        return Convert.FromBase64String(s);
    }
}
