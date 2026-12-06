using System.Linq.Expressions;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Common;

public static class Mappings
{
    public static readonly Expression<Func<Livre, LivreDto>> VersLivreDto = l => new LivreDto(
        l.Id, l.Titre, l.Isbn, l.Resume, l.AnneePublication,
        l.NombreExemplaires, l.NombreDisponibles, l.CouvertureUrl,
        l.AuteurId, l.Auteur.Prenom + " " + l.Auteur.Nom,
        l.CategorieId, l.Categorie.Libelle);

    public static AuteurDto VersDto(this Auteur a) => new(a.Id, a.Nom, a.Prenom, a.Biographie);
    public static CategorieDto VersDto(this Categorie c) => new(c.Id, c.Libelle);
}
