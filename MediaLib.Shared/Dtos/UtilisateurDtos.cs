using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public record UtilisateurAdminDto(
    string Id,
    string Email,
    string Nom,
    string Prenom,
    DateTime DateInscription,
    bool EstActif,
    List<string> Roles);

public class ModifierRoleDto
{
    [Required(ErrorMessage = "Le rôle est obligatoire.")]
    public string Role { get; set; } = string.Empty;
}

public class ModifierProfilDto
{
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100)]
    public string Prenom { get; set; } = string.Empty;
}

/// <summary>Paramètres de GET /api/utilisateurs (query string).</summary>
public record UtilisateurFiltre(
    string? Recherche = null,
    int Page = 1,
    int Taille = 20);