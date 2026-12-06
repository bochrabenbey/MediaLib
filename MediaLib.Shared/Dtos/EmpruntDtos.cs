using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public record EmpruntDto(
    int Id,
    int LivreId,
    string LivreTitre,
    string UtilisateurId,
    string UtilisateurNomComplet,
    string UtilisateurEmail,
    DateTime DateEmprunt,
    DateTime DateRetourPrevue,
    DateTime? DateRetourEffective,
    bool EnCours,
    bool EnRetard);

public class CreerEmpruntDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Livre invalide.")]
    public int LivreId { get; set; }
}

/// <summary>Paramètres de GET /api/emprunts (query string).</summary>
public record EmpruntFiltre(
    bool? EnRetard = null,
    int Page = 1,
    int Taille = 20);
