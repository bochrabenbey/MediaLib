using MediaLib.Api.Common;
using MediaLib.Api.Data;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Services;

public interface ICategorieService
{
    Task<List<CategorieDto>> ListAsync();
    Task<Resultat<CategorieDto>> GetAsync(int id);
    Task<Resultat<CategorieDto>> CreateAsync(CategorieEditDto dto);
    Task<Resultat<CategorieDto>> UpdateAsync(int id, CategorieEditDto dto);
    Task<Resultat<bool>> DeleteAsync(int id);
}

public class CategorieService(MediaLibDbContext db) : ICategorieService
{
    public async Task<List<CategorieDto>> ListAsync() =>
        await db.Categories.AsNoTracking()
            .OrderBy(c => c.Libelle)
            .Select(c => new CategorieDto(c.Id, c.Libelle))
            .ToListAsync();

    public async Task<Resultat<CategorieDto>> GetAsync(int id)
    {
        var c = await db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return c is null
            ? Resultat<CategorieDto>.NonTrouve($"La catégorie {id} n'existe pas.")
            : Resultat<CategorieDto>.Ok(c.VersDto());
    }

    public async Task<Resultat<CategorieDto>> CreateAsync(CategorieEditDto d)
    {
        var libelle = d.Libelle.Trim();
        if (await db.Categories.AnyAsync(c => c.Libelle == libelle))
            return Resultat<CategorieDto>.Conflit("Cette catégorie existe déjà.");

        var c = new Categorie { Libelle = libelle };
        db.Categories.Add(c);
        await db.SaveChangesAsync();
        return Resultat<CategorieDto>.Ok(c.VersDto());
    }

    public async Task<Resultat<CategorieDto>> UpdateAsync(int id, CategorieEditDto d)
    {
        var c = await db.Categories.FindAsync(id);
        if (c is null) return Resultat<CategorieDto>.NonTrouve($"La catégorie {id} n'existe pas.");

        var libelle = d.Libelle.Trim();
        if (await db.Categories.AnyAsync(x => x.Libelle == libelle && x.Id != id))
            return Resultat<CategorieDto>.Conflit("Une autre catégorie porte déjà ce libellé.");

        c.Libelle = libelle;
        await db.SaveChangesAsync();
        return Resultat<CategorieDto>.Ok(c.VersDto());
    }

    public async Task<Resultat<bool>> DeleteAsync(int id)
    {
        var c = await db.Categories.FindAsync(id);
        if (c is null) return Resultat<bool>.NonTrouve($"La catégorie {id} n'existe pas.");

        if (await db.Livres.AnyAsync(l => l.CategorieId == id))
            return Resultat<bool>.Conflit("Cette catégorie est liée à au moins un livre : suppression impossible.");

        db.Categories.Remove(c);
        await db.SaveChangesAsync();
        return Resultat<bool>.Ok(true);
    }
}
