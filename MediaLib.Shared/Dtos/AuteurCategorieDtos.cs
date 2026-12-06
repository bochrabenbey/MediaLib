using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public record AuteurDto(int Id, string Nom, string Prenom, string? Biographie);

public class AuteurEditDto
{
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100)]
    public string Prenom { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Biographie { get; set; }
}

public record CategorieDto(int Id, string Libelle);

public class CategorieEditDto
{
    [Required(ErrorMessage = "Le libellé est obligatoire.")]
    [StringLength(100)]
    public string Libelle { get; set; } = string.Empty;
}
