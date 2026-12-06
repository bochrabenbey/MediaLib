namespace MediaLib.Api.Models;

public class RefreshToken
{
    public int Id { get; set; }

    public string UtilisateurId { get; set; } = string.Empty;
    public Utilisateur Utilisateur { get; set; } = null!;

    /// <summary>Hash SHA-256 du jeton (le jeton en clair n'est jamais stocké).</summary>
    public string TokenHash { get; set; } = string.Empty;

    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
    public DateTime DateExpiration { get; set; }
    public DateTime? DateRevocation { get; set; }

    public bool EstActif => DateRevocation is null && DateExpiration > DateTime.UtcNow;
}
