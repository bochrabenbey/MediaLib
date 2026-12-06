
using MediaLib.Api.Common;
using MediaLib.Api.Services;
using MediaLib.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace MediaLib.Api.Routes;

public static class LivreEndpoints
{
    public static IEndpointRouteBuilder MapLivreEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/livres").WithTags("Livres");

        g.MapGet("/", async ([AsParameters] LivreFiltre filtre, ILivreService s) =>
                TypedResults.Ok(await s.GetPageAsync(filtre)))
            .WithName("ListerLivres")
            .WithSummary("Liste paginée des livres (recherche, filtre catégorie, tri)")
            .Produces<PagedResult<LivreDto>>(StatusCodes.Status200OK);

        g.MapGet("/{id:int}", async (int id, ILivreService s) =>
                (await s.GetByIdAsync(id)).ToHttp(l => TypedResults.Ok(l)))
            .WithName("DetailLivre")
            .WithSummary("Détail d'un livre")
            .Produces<LivreDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // POST
        g.MapPost("/", async (LivreEditDto dto, ILivreService s) =>
        {
            var r = await s.CreateAsync(dto);
            return r.ToHttp(l => TypedResults.Created($"/api/livres/{l.Id}", l));
        })
            .RequireAuthorization(Policies.PeutGererCatalogue)
            .AddEndpointFilter<ValidationFilter<LivreEditDto>>()
            .WithName("CreerLivre")
            .WithSummary("Créer un livre")
            .Produces<LivreDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // PUT
        g.MapPut("/{id:int}", async (int id, LivreEditDto dto, ILivreService s) =>
                (await s.UpdateAsync(id, dto)).ToHttp(l => TypedResults.Ok(l)))
            .RequireAuthorization(Policies.PeutGererCatalogue)
            .AddEndpointFilter<ValidationFilter<LivreEditDto>>()
            .WithName("ModifierLivre")
            .WithSummary("Modifier un livre")
            .Produces<LivreDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // DELETE
        g.MapDelete("/{id:int}", async (int id, ILivreService s) =>
                (await s.DeleteAsync(id)).ToHttp(_ => TypedResults.NoContent()))
            .RequireAuthorization(Policies.PeutGererCatalogue)
            .WithName("SupprimerLivre")
            .WithSummary("Supprimer un livre")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
