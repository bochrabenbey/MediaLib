using MediaLib.Api.Common;
using MediaLib.Api.Data;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Services;

public interface IUtilisateurService
{
    Task<PagedResult<UtilisateurAdminDto>> ListerAsync(UtilisateurFiltre filtre);
    Task<Resultat<UtilisateurAdminDto>> GetAsync(string id);
    Task<Resultat<UtilisateurAdminDto>> ChangerRoleAsync(string id, string role, string adminId);
    Task<Resultat<UtilisateurAdminDto>> ChangerStatutAsync(string id, bool actif, string adminId);
}

public class UtilisateurService(MediaLibDbContext db, UserManager<Utilisateur> users) : IUtilisateurService
{
    public async Task<PagedResult<UtilisateurAdminDto>> ListerAsync(UtilisateurFiltre f)
    {
        var page = Math.Max(1, f.Page);
        var taille = Math.Clamp(f.Taille, 1, 100);

        IQueryable<Utilisateur> q = db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(f.Recherche))
        {
            var t = f.Recherche.Trim();
            q = q.Where(u => u.Nom.Contains(t)
                          || u.Prenom.Contains(t)
                          || (u.Email != null && u.Email.Contains(t)));
        }

        q = q.OrderBy(u => u.Nom).ThenBy(u => u.Prenom).ThenBy(u => u.Id);

        var total = await q.CountAsync();
        var liste = await q.Skip((page - 1) * taille).Take(taille).ToListAsync();

        // Les rôles de toute la page en une seule requête (évite le N+1)
        var ids = liste.Select(u => u.Id).ToList();
        var roles = await (
                from ur in db.UserRoles
                join r in db.Roles on ur.RoleId equals r.Id
                where ids.Contains(ur.UserId)
                select new { ur.UserId, Nom = r.Name })
            .ToListAsync();

        var parUtilisateur = roles
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Nom ?? "").ToList());

        return new PagedResult<UtilisateurAdminDto>
        {
            Items = liste.Select(u => VersDto(u, parUtilisateur.GetValueOrDefault(u.Id) ?? [])).ToList(),
            Page = page,
            PageSize = taille,
            TotalCount = total
        };
    }

    public async Task<Resultat<UtilisateurAdminDto>> GetAsync(string id)
    {
        var user = await users.FindByIdAsync(id);
        return user is null
            ? Resultat<UtilisateurAdminDto>.NonTrouve("Utilisateur introuvable.")
            : Resultat<UtilisateurAdminDto>.Ok(await VersDtoAsync(user));
    }

    public async Task<Resultat<UtilisateurAdminDto>> ChangerRoleAsync(string id, string role, string adminId)
    {
        var roleValide = Roles.Tous.FirstOrDefault(r => r.Equals(role, StringComparison.OrdinalIgnoreCase));
        if (roleValide is null)
            return Resultat<UtilisateurAdminDto>.Invalide(
                $"Rôle inconnu. Valeurs possibles : {string.Join(", ", Roles.Tous)}.");

        // Empêche l'admin de se retirer son propre rôle (et donc de supprimer le dernier admin)
        if (id == adminId)
            return Resultat<UtilisateurAdminDto>.Conflit("Vous ne pouvez pas modifier votre propre rôle.");

        var user = await users.FindByIdAsync(id);
        if (user is null)
            return Resultat<UtilisateurAdminDto>.NonTrouve("Utilisateur introuvable.");

        var actuels = await users.GetRolesAsync(user);
        if (!(actuels.Count == 1 && actuels[0] == roleValide))
        {
            if (actuels.Count > 0)
            {
                var retrait = await users.RemoveFromRolesAsync(user, actuels);
                if (!retrait.Succeeded)
                    return Resultat<UtilisateurAdminDto>.Invalide(
                        string.Join(" ", retrait.Errors.Select(e => e.Description)));
            }

            var ajout = await users.AddToRoleAsync(user, roleValide);
            if (!ajout.Succeeded)
                return Resultat<UtilisateurAdminDto>.Invalide(
                    string.Join(" ", ajout.Errors.Select(e => e.Description)));
        }

        return Resultat<UtilisateurAdminDto>.Ok(await VersDtoAsync(user));
    }

    public async Task<Resultat<UtilisateurAdminDto>> ChangerStatutAsync(string id, bool actif, string adminId)
    {
        if (id == adminId && !actif)
            return Resultat<UtilisateurAdminDto>.Conflit("Vous ne pouvez pas désactiver votre propre compte.");

        var user = await users.FindByIdAsync(id);
        if (user is null)
            return Resultat<UtilisateurAdminDto>.NonTrouve("Utilisateur introuvable.");

        user.EstActif = actif;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
            return Resultat<UtilisateurAdminDto>.Invalide(
                string.Join(" ", result.Errors.Select(e => e.Description)));

        // Compte désactivé : on coupe toutes ses sessions (refresh tokens)
        if (!actif)
        {
            await db.RefreshTokens
                .Where(r => r.UtilisateurId == id && r.DateRevocation == null)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.DateRevocation, (DateTime?)DateTime.UtcNow));
        }

        return Resultat<UtilisateurAdminDto>.Ok(await VersDtoAsync(user));
    }

    // ---------- privé ----------

    private async Task<UtilisateurAdminDto> VersDtoAsync(Utilisateur u) =>
        VersDto(u, [.. await users.GetRolesAsync(u)]);

    private static UtilisateurAdminDto VersDto(Utilisateur u, List<string> roles) =>
        new(u.Id, u.Email ?? string.Empty, u.Nom, u.Prenom, u.DateInscription, u.EstActif, roles);
}
