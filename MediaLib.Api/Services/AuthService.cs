using MediaLib.Api.Common;
using MediaLib.Api.Data;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MediaLib.Api.Services;

public interface IAuthService
{
    Task<Resultat<ProfilDto>> InscrireAsync(InscriptionDto dto);
    Task<Resultat<TokenDto>> ConnecterAsync(ConnexionDto dto);
    Task<Resultat<TokenDto>> RefreshAsync(string refreshToken);
    Task<Resultat<bool>> DeconnecterAsync(string refreshToken);
    Task<Resultat<ProfilDto>> MoiAsync(string userId);
    Task<Resultat<ProfilDto>> ModifierProfilAsync(string userId, ModifierProfilDto dto);
}

public class AuthService(
    UserManager<Utilisateur> users,
    MediaLibDbContext db,
    ITokenService tokens,
    IOptions<JwtOptions> jwtOptions) : IAuthService
{
    private readonly JwtOptions _jwt = jwtOptions.Value;

    public async Task<Resultat<ProfilDto>> InscrireAsync(InscriptionDto dto)
    {
        var email = dto.Email.Trim();
        var user = new Utilisateur
        {
            UserName = email,
            Email = email,
            Nom = dto.Nom.Trim(),
            Prenom = dto.Prenom.Trim(),
            DateInscription = DateTime.UtcNow
        };

        var result = await users.CreateAsync(user, dto.MotDePasse);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail"))
                return Resultat<ProfilDto>.Conflit("Un compte existe déjà avec cet e-mail.");

            return Resultat<ProfilDto>.Invalide(
                string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        await users.AddToRoleAsync(user, Roles.Membre);
        return Resultat<ProfilDto>.Ok(await VersProfilAsync(user));
    }

    public async Task<Resultat<TokenDto>> ConnecterAsync(ConnexionDto dto)
    {
        const string invalide = "E-mail ou mot de passe incorrect.";

        var user = await users.FindByEmailAsync(dto.Email.Trim());
        if (user is null)
            return Resultat<TokenDto>.NonAuthentifie(invalide);

        if (await users.IsLockedOutAsync(user))
            return Resultat<TokenDto>.NonAuthentifie(
                "Compte verrouillé temporairement après trop d'échecs. Réessayez plus tard.");

        if (!await users.CheckPasswordAsync(user, dto.MotDePasse))
        {
            await users.AccessFailedAsync(user);   // incrémente, verrouille après 5 échecs
            return Resultat<TokenDto>.NonAuthentifie(invalide);
        }

        if (!user.EstActif)
            return Resultat<TokenDto>.Interdit("Ce compte est désactivé.");

        await users.ResetAccessFailedCountAsync(user);
        return Resultat<TokenDto>.Ok(await EmettreTokensAsync(user));
    }

    public async Task<Resultat<TokenDto>> RefreshAsync(string refreshToken)
    {
        var hash = tokens.Hacher(refreshToken);
        var rt = await db.RefreshTokens
            .Include(r => r.Utilisateur)
            .FirstOrDefaultAsync(r => r.TokenHash == hash);

        if (rt is null)
            return Resultat<TokenDto>.NonAuthentifie("Refresh token invalide.");

        // Jeton déjà utilisé ou révoqué : possible vol -> on coupe toutes les sessions
        if (rt.DateRevocation is not null)
        {
            await RevoquerTousAsync(rt.UtilisateurId);
            return Resultat<TokenDto>.NonAuthentifie("Refresh token révoqué. Reconnectez-vous.");
        }

        if (rt.DateExpiration <= DateTime.UtcNow)
            return Resultat<TokenDto>.NonAuthentifie("Refresh token expiré. Reconnectez-vous.");

        if (!rt.Utilisateur.EstActif)
            return Resultat<TokenDto>.Interdit("Ce compte est désactivé.");

        rt.DateRevocation = DateTime.UtcNow;                     // rotation : l'ancien jeton meurt
        return Resultat<TokenDto>.Ok(await EmettreTokensAsync(rt.Utilisateur));
    }

    public async Task<Resultat<bool>> DeconnecterAsync(string refreshToken)
    {
        var hash = tokens.Hacher(refreshToken);
        var rt = await db.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == hash);

        if (rt is not null && rt.DateRevocation is null)
        {
            rt.DateRevocation = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }
        return Resultat<bool>.Ok(true);   // idempotent
    }

    public async Task<Resultat<ProfilDto>> MoiAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        return user is null
            ? Resultat<ProfilDto>.NonTrouve("Utilisateur introuvable.")
            : Resultat<ProfilDto>.Ok(await VersProfilAsync(user));
    }

    public async Task<Resultat<ProfilDto>> ModifierProfilAsync(string userId, ModifierProfilDto dto)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null)
            return Resultat<ProfilDto>.NonTrouve("Utilisateur introuvable.");

        user.Nom = dto.Nom.Trim();
        user.Prenom = dto.Prenom.Trim();

        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
            return Resultat<ProfilDto>.Invalide(
                string.Join(" ", result.Errors.Select(e => e.Description)));

        return Resultat<ProfilDto>.Ok(await VersProfilAsync(user));
    }

    // ---------- privé ----------

    private async Task<TokenDto> EmettreTokensAsync(Utilisateur user)
    {
        var roles = await users.GetRolesAsync(user);
        var (access, expiration) = tokens.CreerAccessToken(user, roles);

        var refresh = tokens.GenererRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            UtilisateurId = user.Id,
            TokenHash = tokens.Hacher(refresh),
            DateCreation = DateTime.UtcNow,
            DateExpiration = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays)
        });

        await db.SaveChangesAsync();   // enregistre aussi la révocation de l'ancien jeton
        return new TokenDto(access, refresh, expiration);
    }

    private Task RevoquerTousAsync(string userId) =>
        db.RefreshTokens
          .Where(r => r.UtilisateurId == userId && r.DateRevocation == null)
          .ExecuteUpdateAsync(s => s.SetProperty(r => r.DateRevocation, (DateTime?)DateTime.UtcNow));

    private async Task<ProfilDto> VersProfilAsync(Utilisateur u) =>
        new(u.Id, u.Email ?? string.Empty, u.Nom, u.Prenom, u.DateInscription,
            [.. await users.GetRolesAsync(u)]);
}