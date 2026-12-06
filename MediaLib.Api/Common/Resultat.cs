namespace MediaLib.Api.Common;

public enum ErreurType { Aucune, NonTrouve, Conflit, Invalide, NonAuthentifie, Interdit }

public record Resultat<T>(T? Valeur, ErreurType Erreur = ErreurType.Aucune, string? Message = null)
{
    public bool Succes => Erreur == ErreurType.Aucune;

    public static Resultat<T> Ok(T valeur) => new(valeur);
    public static Resultat<T> NonTrouve(string message) => new(default, ErreurType.NonTrouve, message);
    public static Resultat<T> Conflit(string message) => new(default, ErreurType.Conflit, message);
    public static Resultat<T> Invalide(string message) => new(default, ErreurType.Invalide, message);
    public static Resultat<T> NonAuthentifie(string message) => new(default, ErreurType.NonAuthentifie, message);
    public static Resultat<T> Interdit(string message) => new(default, ErreurType.Interdit, message);
}

public static class ResultatExtensions
{
    /// <summary>Convertit un Resultat en réponse HTTP (400, 401, 403, 404, 409 ou succès).</summary>
    public static IResult ToHttp<T>(this Resultat<T> r, Func<T, IResult> succes) => r.Erreur switch
    {
        ErreurType.Aucune => succes(r.Valeur!),
        ErreurType.NonTrouve => TypedResults.Problem(r.Message, statusCode: 404, title: "Ressource introuvable"),
        ErreurType.Conflit => TypedResults.Problem(r.Message, statusCode: 409, title: "Conflit"),
        ErreurType.NonAuthentifie => TypedResults.Problem(r.Message, statusCode: 401, title: "Non authentifié"),
        ErreurType.Interdit => TypedResults.Problem(r.Message, statusCode: 403, title: "Accès interdit"),
        _ => TypedResults.Problem(r.Message, statusCode: 400, title: "Requête invalide")
    };
}