using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public record LivreDto(
    int Id,
    string Titre,
    string Isbn,
    string? Resume,
    int AnneePublication,
    int NombreExemplaires,
    int NombreDisponibles,
    string? CouvertureUrl,
    int AuteurId,
    string AuteurNomComplet,
    int CategorieId,
    string CategorieLibelle);

/// <summary>Utilisé pour la création ET la modification (POST / PUT).</summary>
public class LivreEditDto
{
    [Required(ErrorMessage = "Le titre est obligatoire.")]
    [StringLength(250)]
    public string Titre { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'ISBN est obligatoire.")]
    [RegularExpression(@"^(\d{9}[\dXx]|\d{13})$",
        ErrorMessage = "ISBN invalide : 10 ou 13 caractères (chiffres).")]
    public string Isbn { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Resume { get; set; }

    [Range(1000, 2100, ErrorMessage = "Année invalide.")]
    public int AnneePublication { get; set; } = DateTime.Now.Year;

    [Range(1, 1000, ErrorMessage = "Au moins 1 exemplaire.")]
    public int NombreExemplaires { get; set; } = 1;

    [Url(ErrorMessage = "URL invalide.")]
    [StringLength(500)]
    public string? CouvertureUrl { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choisissez un auteur.")]
    public int AuteurId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choisissez une catégorie.")]
    public int CategorieId { get; set; }
}

/// <summary>Paramètres de la liste paginée (query string).</summary>
public record LivreFiltre(
    string? Recherche = null,
    int? CategorieId = null,
    string? Tri = null,      // titre | titre_desc | annee | annee_desc | auteur
    int Page = 1,
    int Taille = 10);
