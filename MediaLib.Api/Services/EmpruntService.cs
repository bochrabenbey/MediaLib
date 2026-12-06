using System.Linq.Expressions;
using MediaLib.Api.Common;
using MediaLib.Api.Data;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Services;

public interface IEmpruntService
{
    Task<Resultat<EmpruntDto>> EmprunterAsync(string userId, int livreId);
    Task<List<EmpruntDto>> MesEmpruntsAsync(string userId);
    Task<Resultat<EmpruntDto>> GetAsync(int id, string userId, bool estPersonnel);
    Task<Resultat<EmpruntDto>> RetournerAsync(int id);
    Task<PagedResult<EmpruntDto>> ListerAsync(EmpruntFiltre filtre);
}

public class EmpruntService(MediaLibDbContext db) : IEmpruntService
{
    public const int DureeJours = 21;
    public const int MaxEmpruntsEnCours = 5;

    // Projection EF -> DTO (EnCours / EnRetard calculés en SQL)
    private static Expression<Func<Emprunt, EmpruntDto>> Projection(DateTime now) => e => new EmpruntDto(
        e.Id,
        e.LivreId,
        e.Livre.Titre,
        e.UtilisateurId,
        e.Utilisateur.Prenom + " " + e.Utilisateur.Nom,
        e.Utilisateur.Email ?? "",
        e.DateEmprunt,
        e.DateRetourPrevue,
        e.DateRetourEffective,
        e.DateRetourEffective == null,
        e.DateRetourEffective == null && e.DateRetourPrevue < now);

    public async Task<Resultat<EmpruntDto>> EmprunterAsync(string userId, int livreId)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null || !user.EstActif)
            return Resultat<EmpruntDto>.Interdit("Compte introuvable ou désactivé.");

        if (!await db.Livres.AnyAsync(l => l.Id == livreId))
            return Resultat<EmpruntDto>.NonTrouve($"Le livre {livreId} n'existe pas.");

        // Règle : 5 emprunts en cours maximum
        var enCours = await db.Emprunts
            .CountAsync(e => e.UtilisateurId == userId && e.DateRetourEffective == null);
        if (enCours >= MaxEmpruntsEnCours)
            return Resultat<EmpruntDto>.Conflit(
                $"Limite atteinte : {MaxEmpruntsEnCours} emprunts en cours maximum.");

        // Règle : pas deux fois le même livre en même temps
        if (await db.Emprunts.AnyAsync(e =>
                e.UtilisateurId == userId && e.LivreId == livreId && e.DateRetourEffective == null))
            return Resultat<EmpruntDto>.Conflit("Vous avez déjà emprunté ce livre.");

        await using var tx = await db.Database.BeginTransactionAsync();

        // Règle : exemplaire disponible. Mise à jour atomique : évite que deux
        // membres prennent le dernier exemplaire en même temps.
        var maj = await db.Livres
            .Where(l => l.Id == livreId && l.NombreDisponibles > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.NombreDisponibles, l => l.NombreDisponibles - 1));

        if (maj == 0)
            return Resultat<EmpruntDto>.Conflit("Aucun exemplaire disponible.");   // la transaction est annulée

        var now = DateTime.UtcNow;
        var emprunt = new Emprunt
        {
            LivreId = livreId,
            UtilisateurId = userId,
            DateEmprunt = now,
            DateRetourPrevue = now.AddDays(DureeJours)   // Règle : 21 jours
        };
        db.Emprunts.Add(emprunt);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return await ChargerAsync(emprunt.Id);
    }

    public async Task<List<EmpruntDto>> MesEmpruntsAsync(string userId) =>
        await db.Emprunts.AsNoTracking()
            .Where(e => e.UtilisateurId == userId)
            .OrderBy(e => e.DateRetourEffective != null)      // en cours d'abord
            .ThenByDescending(e => e.DateEmprunt)
            .Select(Projection(DateTime.UtcNow))
            .ToListAsync();

    public async Task<Resultat<EmpruntDto>> GetAsync(int id, string userId, bool estPersonnel)
    {
        var r = await ChargerAsync(id);
        if (!r.Succes) return r;

        // Propriété : un membre ne lit que ses propres emprunts
        if (!estPersonnel && r.Valeur!.UtilisateurId != userId)
            return Resultat<EmpruntDto>.Interdit("Cet emprunt ne vous appartient pas.");

        return r;
    }

    public async Task<Resultat<EmpruntDto>> RetournerAsync(int id)
    {
        var emprunt = await db.Emprunts.FirstOrDefaultAsync(e => e.Id == id);
        if (emprunt is null)
            return Resultat<EmpruntDto>.NonTrouve($"L'emprunt {id} n'existe pas.");
        if (emprunt.DateRetourEffective is not null)
            return Resultat<EmpruntDto>.Conflit("Ce livre a déjà été retourné.");

        await using var tx = await db.Database.BeginTransactionAsync();

        emprunt.DateRetourEffective = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await db.Livres
            .Where(l => l.Id == emprunt.LivreId)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.NombreDisponibles, l => l.NombreDisponibles + 1));

        await tx.CommitAsync();
        return await ChargerAsync(id);
    }

    public async Task<PagedResult<EmpruntDto>> ListerAsync(EmpruntFiltre f)
    {
        var page = Math.Max(1, f.Page);
        var taille = Math.Clamp(f.Taille, 1, 100);
        var now = DateTime.UtcNow;

        IQueryable<Emprunt> q = db.Emprunts.AsNoTracking();

        if (f.EnRetard == true)
        {
            q = q.Where(e => e.DateRetourEffective == null && e.DateRetourPrevue < now)
                 .OrderBy(e => e.DateRetourPrevue);          // les plus en retard d'abord
        }
        else
        {
            q = q.OrderByDescending(e => e.DateEmprunt);
        }

        var total = await q.CountAsync();
        var items = await q.Skip((page - 1) * taille).Take(taille)
                           .Select(Projection(now))
                           .ToListAsync();

        return new PagedResult<EmpruntDto>
        {
            Items = items,
            Page = page,
            PageSize = taille,
            TotalCount = total
        };
    }

    // ---------- privé ----------

    private async Task<Resultat<EmpruntDto>> ChargerAsync(int id)
    {
        var dto = await db.Emprunts.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(Projection(DateTime.UtcNow))
            .FirstOrDefaultAsync();

        return dto is null
            ? Resultat<EmpruntDto>.NonTrouve($"L'emprunt {id} n'existe pas.")
            : Resultat<EmpruntDto>.Ok(dto);
    }
}
