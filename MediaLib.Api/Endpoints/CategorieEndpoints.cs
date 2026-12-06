
using MediaLib.Api.Common;
using MediaLib.Api.Services;
using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Routes;

public static class CategorieEndpoints
{
    public static IEndpointRouteBuilder MapCategorieEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/categories").WithTags("Catégories");

        g.MapGet("/", async (ICategorieService s) => TypedResults.Ok(await s.ListAsync()))
            .WithName("ListerCategories").WithSummary("Liste des catégories")
            .Produces<List<CategorieDto>>(StatusCodes.Status200OK);

        g.MapGet("/{id:int}", async (int id, ICategorieService s) =>
                (await s.GetAsync(id)).ToHttp(c => TypedResults.Ok(c)))
            .WithName("DetailCategorie").WithSummary("Détail d'une catégorie")
            .Produces<CategorieDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // POST
        g.MapPost("/", async (CategorieEditDto dto, ICategorieService s) =>
                (await s.CreateAsync(dto)).ToHttp(c => TypedResults.Created($"/api/categories/{c.Id}", c)))
            .RequireAuthorization(Policies.PeutGererCatalogue)
            .AddEndpointFilter<ValidationFilter<CategorieEditDto>>()
            .WithName("CreerCategorie").WithSummary("Créer une catégorie")
            .Produces<CategorieDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // PUT
        g.MapPut("/{id:int}", async (int id, CategorieEditDto dto, ICategorieService s) =>
                (await s.UpdateAsync(id, dto)).ToHttp(c => TypedResults.Ok(c)))
            .RequireAuthorization(Policies.PeutGererCatalogue)
            .AddEndpointFilter<ValidationFilter<CategorieEditDto>>()
            .WithName("ModifierCategorie").WithSummary("Modifier une catégorie")
            .Produces<CategorieDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // DELETE
        g.MapDelete("/{id:int}", async (int id, ICategorieService s) =>
                (await s.DeleteAsync(id)).ToHttp(_ => TypedResults.NoContent()))
            .RequireAuthorization(Policies.PeutGererCatalogue)
            .WithName("SupprimerCategorie").WithSummary("Supprimer une catégorie (refusé si elle a des livres)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
