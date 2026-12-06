using System.Security.Claims;
using MediaLib.Api.Common;
using MediaLib.Api.Services;
using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Routes;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/auth").WithTags("Authentification");

        g.MapPost("/inscription", async (InscriptionDto dto, IAuthService s) =>
                (await s.InscrireAsync(dto)).ToHttp(p => TypedResults.Created("/api/auth/moi", p)))
            .AddEndpointFilter<ValidationFilter<InscriptionDto>>()
            .RequireRateLimiting("auth")
            .WithName("Inscription")
            .WithSummary("Créer un compte (rôle Membre)")
            .Produces<ProfilDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        g.MapPost("/connexion", async (ConnexionDto dto, IAuthService s) =>
                (await s.ConnecterAsync(dto)).ToHttp(t => TypedResults.Ok(t)))
            .AddEndpointFilter<ValidationFilter<ConnexionDto>>()
            .RequireRateLimiting("auth")
            .WithName("Connexion")
            .WithSummary("Se connecter : renvoie un access token JWT et un refresh token")
            .Produces<TokenDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        g.MapPost("/refresh", async (RefreshDto dto, IAuthService s) =>
                (await s.RefreshAsync(dto.RefreshToken)).ToHttp(t => TypedResults.Ok(t)))
            .AddEndpointFilter<ValidationFilter<RefreshDto>>()
            .RequireRateLimiting("auth")
            .WithName("RefreshToken")
            .WithSummary("Renouveler l'access token (le refresh token est renouvelé aussi)")
            .Produces<TokenDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        g.MapPost("/deconnexion", async (RefreshDto dto, IAuthService s) =>
                (await s.DeconnecterAsync(dto.RefreshToken)).ToHttp(_ => TypedResults.NoContent()))
            .AddEndpointFilter<ValidationFilter<RefreshDto>>()
            .RequireRateLimiting("auth")
            .WithName("Deconnexion")
            .WithSummary("Se déconnecter : révoque le refresh token")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        g.MapGet("/moi", async (ClaimsPrincipal user, IAuthService s) =>
                (await s.MoiAsync(user.GetUserId()!)).ToHttp(p => TypedResults.Ok(p)))
            
            .RequireAuthorization()
            .WithName("MonProfil")
            .WithSummary("Profil de l'utilisateur connecté")
            .Produces<ProfilDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
        g.MapPut("/moi", async (ModifierProfilDto dto, ClaimsPrincipal user, IAuthService s) =>
        (await s.ModifierProfilAsync(user.GetUserId()!, dto)).ToHttp(p => TypedResults.Ok(p)))
    .AddEndpointFilter<ValidationFilter<ModifierProfilDto>>()
    .RequireAuthorization()
    .WithName("ModifierMonProfil")
    .WithSummary("Modifier mon profil (nom, prénom)")
    .Produces<ProfilDto>(StatusCodes.Status200OK)
    .ProducesValidationProblem()
    .ProducesProblem(StatusCodes.Status401Unauthorized)
    .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }
}
