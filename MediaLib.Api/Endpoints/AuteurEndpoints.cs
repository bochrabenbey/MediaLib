
using MediaLib.Api.Common;
using MediaLib.Api.Services;
using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Routes;

public static class AuteurEndpoints
{
    public static IEndpointRouteBuilder MapAuteurEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/auteurs").WithTags("Auteurs");

        g.MapGet("/", async (IAuteurService s) => TypedResults.Ok(await s.ListAsync()))
            .WithName("ListerAuteurs").WithSummary("Liste des auteurs")
            .Produces<List<AuteurDto>>(StatusCodes.Status200OK);

        g.MapGet("/{id:int}", async (int id, IAuteurService s) =>
                (await s.GetAsync(id)).ToHttp(a => TypedResults.Ok(a)))
            .WithName("DetailAuteur").WithSummary("Détail d'un auteur")
            .Produces<AuteurDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // POST
        g.MapPost("/", async (AuteurEditDto dto, IAuteurService s) =>
                (await s.CreateAsync(dto)).ToHttp(a => TypedResults.Created($"/api/auteurs/{a.Id}", a)))
            .RequireAuthorization(Policies.PeutGererCatalogue)
            .AddEndpointFilter<ValidationFilter<AuteurEditDto>>()
            .WithName("CreerAuteur").WithSummary("Créer un auteur")
            .Produces<AuteurDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        // PUT
        g.MapPut("/{id:int}", async (int id, AuteurEditDto dto, IAuteurService s) =>
                (await s.UpdateAsync(id, dto)).ToHttp(a => TypedResults.Ok(a)))
            .RequireAuthorization(Policies.PeutGererCatalogue)
            .AddEndpointFilter<ValidationFilter<AuteurEditDto>>()
            .WithName("ModifierAuteur").WithSummary("Modifier un auteur")
            .Produces<AuteurDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // DELETE
        g.MapDelete("/{id:int}", async (int id, IAuteurService s) =>
                (await s.DeleteAsync(id)).ToHttp(_ => TypedResults.NoContent()))
            .RequireAuthorization(Policies.PeutGererCatalogue)
            .WithName("SupprimerAuteur").WithSummary("Supprimer un auteur (refusé s'il a des livres)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
