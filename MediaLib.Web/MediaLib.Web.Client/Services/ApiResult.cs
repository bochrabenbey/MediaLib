namespace MediaLib.Web.Client.Services;

public record ApiResult<T>(T? Valeur, string? Erreur)
{
    public bool Ok => Erreur is null;
}