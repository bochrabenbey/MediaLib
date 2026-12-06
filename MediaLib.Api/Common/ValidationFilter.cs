using System.ComponentModel.DataAnnotations;

namespace MediaLib.Api.Common;

public class ValidationFilter<T> : IEndpointFilter where T : class
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var dto = context.Arguments.OfType<T>().FirstOrDefault();
        if (dto is null)
            return TypedResults.Problem("Corps de requête manquant.", statusCode: 400);

        var erreurs = new List<ValidationResult>();
        if (!Validator.TryValidateObject(dto, new ValidationContext(dto), erreurs, validateAllProperties: true))
        {
            var dict = erreurs
                .GroupBy(e => e.MemberNames.FirstOrDefault() ?? string.Empty)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage ?? "Valeur invalide.").ToArray());

            return TypedResults.ValidationProblem(dict);
        }

        return await next(context);
    }
}
