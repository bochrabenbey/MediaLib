using System.Security.Claims;
using MediaLib.Api.Common;
using MediaLib.Api.Services;
using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Routes;

public static class UtilisateurEndpoints
{
    public static IEndpointRouteBuilder MapUtilisateurEndpoints(this IEndpointRouteBuilder app)
    {
        // Toutes les routes du groupe sont réservées à l'Admin
        var g = app.MapGroup("/api/utilisateurs")
                   .WithTags("Utilisateurs (Admin)")
                   .RequireAuthorization(Policies.EstAdmin);

        g.MapGet("/", async ([AsParameters] UtilisateurFiltre filtre, IUtilisateurService s) =>
                TypedResults.Ok(await s.ListerAsync(filtre)))
            .WithName("ListerUtilisateurs")
            .WithSummary("Liste paginée des utilisateurs (recherche nom, prénom, e-mail)")
            .Produces<PagedResult<UtilisateurAdminDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        g.MapGet("/{id}", async (string id, IUtilisateurService s) =>
                (await s.GetAsync(id)).ToHttp(u => TypedResults.Ok(u)))
            .WithName("DetailUtilisateur")
            .WithSummary("Détail d'un utilisateur")
            .Produces<UtilisateurAdminDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        g.MapPut("/{id}/role", async (string id, ModifierRoleDto dto, ClaimsPrincipal user, IUtilisateurService s) =>
                (await s.ChangerRoleAsync(id, dto.Role, user.GetUserId()!)).ToHttp(u => TypedResults.Ok(u)))
            .AddEndpointFilter<ValidationFilter<ModifierRoleDto>>()
            .WithName("ChangerRoleUtilisateur")
            .WithSummary("Attribuer un rôle (Membre, Bibliothecaire, Admin)")
            .Produces<UtilisateurAdminDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        g.MapPost("/{id}/desactiver", async (string id, ClaimsPrincipal user, IUtilisateurService s) =>
                (await s.ChangerStatutAsync(id, false, user.GetUserId()!)).ToHttp(u => TypedResults.Ok(u)))
            .WithName("DesactiverUtilisateur")
            .WithSummary("Désactiver un compte (révoque ses sessions)")
            .Produces<UtilisateurAdminDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        g.MapPost("/{id}/activer", async (string id, ClaimsPrincipal user, IUtilisateurService s) =>
                (await s.ChangerStatutAsync(id, true, user.GetUserId()!)).ToHttp(u => TypedResults.Ok(u)))
            .WithName("ActiverUtilisateur")
            .WithSummary("Réactiver un compte")
            .Produces<UtilisateurAdminDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
