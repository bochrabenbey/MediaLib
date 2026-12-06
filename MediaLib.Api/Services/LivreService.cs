using MediaLib.Api.Common;
using MediaLib.Api.Data;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Services;

public interface ILivreService
{
    Task<PagedResult<LivreDto>> GetPageAsync(LivreFiltre filtre);
    Task<Resultat<LivreDto>> GetByIdAsync(int id);
    Task<Resultat<LivreDto>> CreateAsync(LivreEditDto dto);
    Task<Resultat<LivreDto>> UpdateAsync(int id, LivreEditDto dto);
    Task<Resultat<bool>> DeleteAsync(int id);
}

public class LivreService(MediaLibDbContext db) : ILivreService
{
    public async Task<PagedResult<LivreDto>> GetPageAsync(LivreFiltre f)
    {
        var page = Math.Max(1, f.Page);
        var taille = Math.Clamp(f.Taille, 1, 50);

        IQueryable<Livre> q = db.Livres.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(f.Recherche))
        {
            var t = f.Recherche.Trim();
            q = q.Where(l => l.Titre.Contains(t)
                          || l.Auteur.Nom.Contains(t)
                          || l.Auteur.Prenom.Contains(t));
        }

        if (f.CategorieId is int cat)
            q = q.Where(l => l.CategorieId == cat);

        q = f.Tri?.ToLowerInvariant() switch
        {
            "recent" => q.OrderByDescending(l => l.Id),
            "titre_desc" => q.OrderByDescending(l => l.Titre).ThenBy(l => l.Id),
            "annee" => q.OrderBy(l => l.AnneePublication).ThenBy(l => l.Id),
            "annee_desc" => q.OrderByDescending(l => l.AnneePublication).ThenBy(l => l.Id),
            "auteur" => q.OrderBy(l => l.Auteur.Nom).ThenBy(l => l.Titre),
            _ => q.OrderBy(l => l.Titre).ThenBy(l => l.Id)
        };

        var total = await q.CountAsync();
        var items = await q.Skip((page - 1) * taille).Take(taille)
                           .Select(Mappings.VersLivreDto)
                           .ToListAsync();

        return new PagedResult<LivreDto>
        {
            Items = items,
            Page = page,
            PageSize = taille,
            TotalCount = total
        };
    }

    public async Task<Resultat<LivreDto>> GetByIdAsync(int id)
    {
        var dto = await db.Livres.AsNoTracking()
            .Where(l => l.Id == id)
            .Select(Mappings.VersLivreDto)
            .FirstOrDefaultAsync();

        return dto is null
            ? Resultat<LivreDto>.NonTrouve($"Le livre {id} n'existe pas.")
            : Resultat<LivreDto>.Ok(dto);
    }

    public async Task<Resultat<LivreDto>> CreateAsync(LivreEditDto d)
    {
        var isbn = d.Isbn.Trim().ToUpperInvariant();

        if (!await db.Auteurs.AnyAsync(a => a.Id == d.AuteurId))
            return Resultat<LivreDto>.Invalide("Auteur introuvable.");
        if (!await db.Categories.AnyAsync(c => c.Id == d.CategorieId))
            return Resultat<LivreDto>.Invalide("Catégorie introuvable.");
        if (await db.Livres.AnyAsync(l => l.Isbn == isbn))
            return Resultat<LivreDto>.Conflit("Un livre avec cet ISBN existe déjà.");

        var livre = new Livre
        {
            Titre = d.Titre.Trim(),
            Isbn = isbn,
            Resume = d.Resume,
            AnneePublication = d.AnneePublication,
            NombreExemplaires = d.NombreExemplaires,
            NombreDisponibles = d.NombreExemplaires,
            CouvertureUrl = d.CouvertureUrl,
            AuteurId = d.AuteurId,
            CategorieId = d.CategorieId
        };

        db.Livres.Add(livre);
        await db.SaveChangesAsync();
        return await GetByIdAsync(livre.Id);
    }

    public async Task<Resultat<LivreDto>> UpdateAsync(int id, LivreEditDto d)
    {
        var livre = await db.Livres.FindAsync(id);
        if (livre is null)
            return Resultat<LivreDto>.NonTrouve($"Le livre {id} n'existe pas.");

        var isbn = d.Isbn.Trim().ToUpperInvariant();

        if (!await db.Auteurs.AnyAsync(a => a.Id == d.AuteurId))
            return Resultat<LivreDto>.Invalide("Auteur introuvable.");
        if (!await db.Categories.AnyAsync(c => c.Id == d.CategorieId))
            return Resultat<LivreDto>.Invalide("Catégorie introuvable.");
        if (await db.Livres.AnyAsync(l => l.Isbn == isbn && l.Id != id))
            return Resultat<LivreDto>.Conflit("Un autre livre utilise déjà cet ISBN.");

        // Exemplaires actuellement empruntés
        var enCours = livre.NombreExemplaires - livre.NombreDisponibles;
        if (d.NombreExemplaires < enCours)
            return Resultat<LivreDto>.Invalide(
                $"Impossible : {enCours} exemplaire(s) sont actuellement empruntés.");

        livre.Titre = d.Titre.Trim();
        livre.Isbn = isbn;
        livre.Resume = d.Resume;
        livre.AnneePublication = d.AnneePublication;
        livre.NombreExemplaires = d.NombreExemplaires;
        livre.NombreDisponibles = d.NombreExemplaires - enCours;
        livre.CouvertureUrl = d.CouvertureUrl;
        livre.AuteurId = d.AuteurId;
        livre.CategorieId = d.CategorieId;

        await db.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<Resultat<bool>> DeleteAsync(int id)
    {
        var livre = await db.Livres.FindAsync(id);
        if (livre is null)
            return Resultat<bool>.NonTrouve($"Le livre {id} n'existe pas.");

        if (await db.Emprunts.AnyAsync(e => e.LivreId == id))
            return Resultat<bool>.Conflit("Ce livre a des emprunts associés et ne peut pas être supprimé.");

        db.Livres.Remove(livre);
        await db.SaveChangesAsync();
        return Resultat<bool>.Ok(true);
    }
}
