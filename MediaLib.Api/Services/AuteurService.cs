using MediaLib.Api.Common;
using MediaLib.Api.Data;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Services;

public interface IAuteurService
{
    Task<List<AuteurDto>> ListAsync();
    Task<Resultat<AuteurDto>> GetAsync(int id);
    Task<Resultat<AuteurDto>> CreateAsync(AuteurEditDto dto);
    Task<Resultat<AuteurDto>> UpdateAsync(int id, AuteurEditDto dto);
    Task<Resultat<bool>> DeleteAsync(int id);
}

public class AuteurService(MediaLibDbContext db) : IAuteurService
{
    public async Task<List<AuteurDto>> ListAsync() =>
        await db.Auteurs.AsNoTracking()
            .OrderBy(a => a.Nom).ThenBy(a => a.Prenom)
            .Select(a => new AuteurDto(a.Id, a.Nom, a.Prenom, a.Biographie))
            .ToListAsync();

    public async Task<Resultat<AuteurDto>> GetAsync(int id)
    {
        var a = await db.Auteurs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return a is null
            ? Resultat<AuteurDto>.NonTrouve($"L'auteur {id} n'existe pas.")
            : Resultat<AuteurDto>.Ok(a.VersDto());
    }

    public async Task<Resultat<AuteurDto>> CreateAsync(AuteurEditDto d)
    {
        var a = new Auteur { Nom = d.Nom.Trim(), Prenom = d.Prenom.Trim(), Biographie = d.Biographie };
        db.Auteurs.Add(a);
        await db.SaveChangesAsync();
        return Resultat<AuteurDto>.Ok(a.VersDto());
    }

    public async Task<Resultat<AuteurDto>> UpdateAsync(int id, AuteurEditDto d)
    {
        var a = await db.Auteurs.FindAsync(id);
        if (a is null) return Resultat<AuteurDto>.NonTrouve($"L'auteur {id} n'existe pas.");

        a.Nom = d.Nom.Trim();
        a.Prenom = d.Prenom.Trim();
        a.Biographie = d.Biographie;
        await db.SaveChangesAsync();
        return Resultat<AuteurDto>.Ok(a.VersDto());
    }

    public async Task<Resultat<bool>> DeleteAsync(int id)
    {
        var a = await db.Auteurs.FindAsync(id);
        if (a is null) return Resultat<bool>.NonTrouve($"L'auteur {id} n'existe pas.");

        if (await db.Livres.AnyAsync(l => l.AuteurId == id))
            return Resultat<bool>.Conflit("Cet auteur est lié à au moins un livre : suppression impossible.");

        db.Auteurs.Remove(a);
        await db.SaveChangesAsync();
        return Resultat<bool>.Ok(true);
    }
}
