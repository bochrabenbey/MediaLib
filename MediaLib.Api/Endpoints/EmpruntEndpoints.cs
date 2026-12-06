using System.Security.Claims;
using MediaLib.Api.Common;
using MediaLib.Api.Models;
using MediaLib.Api.Services;
using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Routes;

public static class EmpruntEndpoints
{
    public static IEndpointRouteBuilder MapEmpruntEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/emprunts").WithTags("Emprunts");

        // POST /api/emprunts : emprunter un livre
        g.MapPost("/", async (CreerEmpruntDto dto, ClaimsPrincipal user, IEmpruntService s) =>
                (await s.EmprunterAsync(user.GetUserId()!, dto.LivreId))
                    .ToHttp(e => TypedResults.Created($"/api/emprunts/{e.Id}", e)))
            .AddEndpointFilter<ValidationFilter<CreerEmpruntDto>>()
            .RequireAuthorization(Policies.PeutEmprunter)
            .WithName("Emprunter")
            .WithSummary("Emprunter un livre (21 jours, 5 emprunts en cours maximum)")
            .Produces<EmpruntDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // GET /api/emprunts/moi : mes emprunts (en cours + historique)
        g.MapGet("/moi", async (ClaimsPrincipal user, IEmpruntService s) =>
                TypedResults.Ok(await s.MesEmpruntsAsync(user.GetUserId()!)))
            .RequireAuthorization(Policies.PeutEmprunter)
            .WithName("MesEmprunts")
            .WithSummary("Mes emprunts en cours et mon historique")
            .Produces<List<EmpruntDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        // GET /api/emprunts/{id} : détail (propriétaire ou personnel)
        g.MapGet("/{id:int}", async (int id, ClaimsPrincipal user, IEmpruntService s) =>
        {
            var estPersonnel = user.IsInRole(Roles.Bibliothecaire) || user.IsInRole(Roles.Admin);
            return (await s.GetAsync(id, user.GetUserId()!, estPersonnel))
                .ToHttp(e => TypedResults.Ok(e));
        })
            .RequireAuthorization(Policies.PeutEmprunter)
            .WithName("DetailEmprunt")
            .WithSummary("Détail d'un emprunt (le sien, ou n'importe lequel pour le personnel)")
            .Produces<EmpruntDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // POST /api/emprunts/{id}/retour : enregistrer un retour
        g.MapPost("/{id:int}/retour", async (int id, IEmpruntService s) =>
                (await s.RetournerAsync(id)).ToHttp(e => TypedResults.Ok(e)))
            .RequireAuthorization(Policies.PeutGererCatalogue)
            .WithName("RetourEmprunt")
            .WithSummary("Enregistrer le retour d'un livre")
            .Produces<EmpruntDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // GET /api/emprunts?enRetard=true : tous les emprunts
        g.MapGet("/", async ([AsParameters] EmpruntFiltre filtre, IEmpruntService s) =>
                TypedResults.Ok(await s.ListerAsync(filtre)))
            .RequireAuthorization(Policies.PeutGererCatalogue)
            .WithName("ListerEmprunts")
            .WithSummary("Tous les emprunts, filtrables par retard (enRetard=true)")
            .Produces<PagedResult<EmpruntDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }
}
