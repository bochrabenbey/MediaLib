using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class InscriptionDto
{
    [Required(ErrorMessage = "L'e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "E-mail invalide.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100)]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "8 caractères minimum.")]
    public string MotDePasse { get; set; } = string.Empty;

    [Compare(nameof(MotDePasse), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    public string ConfirmationMotDePasse { get; set; } = string.Empty;
}

public class ConnexionDto
{
    [Required(ErrorMessage = "L'e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "E-mail invalide.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    public string MotDePasse { get; set; } = string.Empty;
}

public class RefreshDto
{
    [Required(ErrorMessage = "Le refresh token est obligatoire.")]
    public string RefreshToken { get; set; } = string.Empty;
}

public record TokenDto(string AccessToken, string RefreshToken, DateTime ExpirationAccessToken);

public record ProfilDto(
    string Id,
    string Email,
    string Nom,
    string Prenom,
    DateTime DateInscription,
    List<string> Roles);
