using MediaLib.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<MediaLibDbContext>();
        await db.Database.MigrateAsync();

        await SeedRolesEtUtilisateursAsync(services);
        await SeedCatalogueAsync(db);
    }

    private static async Task SeedRolesEtUtilisateursAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<Utilisateur>>();

        foreach (var role in Roles.Tous)
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        var comptes = new[]
        {
            (Email: "membre@medialib.tn", Mdp: "Membre123", Nom: "Ben Ali",  Prenom: "Sami",  Role: Roles.Membre),
            (Email: "biblio@medialib.tn", Mdp: "Biblio123", Nom: "Trabelsi", Prenom: "Leila", Role: Roles.Bibliothecaire),
            (Email: "admin@medialib.tn",  Mdp: "Admin1234", Nom: "Gharbi",   Prenom: "Karim", Role: Roles.Admin),
        };

        foreach (var c in comptes)
        {
            if (await userManager.FindByEmailAsync(c.Email) is not null) continue;

            var user = new Utilisateur
            {
                UserName = c.Email,
                Email = c.Email,
                EmailConfirmed = true,
                Nom = c.Nom,
                Prenom = c.Prenom,
                DateInscription = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(user, c.Mdp);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    string.Join("; ", result.Errors.Select(e => e.Description)));

            await userManager.AddToRoleAsync(user, c.Role);
        }
    }

    private static async Task SeedCatalogueAsync(MediaLibDbContext db)
    {
        if (await db.Livres.AnyAsync()) return;

        var auteurs = new List<Auteur>
        {
            new() { Prenom = "Victor", Nom = "Hugo", Biographie = "Écrivain français du XIXe siècle, figure majeure du romantisme." },
            new() { Prenom = "Albert", Nom = "Camus", Biographie = "Écrivain et philosophe français, prix Nobel de littérature 1957." },
            new() { Prenom = "Agatha", Nom = "Christie", Biographie = "Reine britannique du roman policier." },
            new() { Prenom = "Isaac", Nom = "Asimov", Biographie = "Auteur américain de science-fiction et de vulgarisation." },
            new() { Prenom = "Jules", Nom = "Verne", Biographie = "Pionnier français du roman d'aventures et d'anticipation." },
            new() { Prenom = "Émile", Nom = "Zola", Biographie = "Chef de file du naturalisme français." },
            new() { Prenom = "Antoine", Nom = "de Saint-Exupéry", Biographie = "Aviateur et écrivain français." },
            new() { Prenom = "Frank", Nom = "Herbert", Biographie = "Auteur américain de science-fiction, créateur de Dune." },
            new() { Prenom = "Assia", Nom = "Djebar", Biographie = "Romancière et cinéaste algérienne d'expression française." },
            new() { Prenom = "Albert", Nom = "Memmi", Biographie = "Écrivain et essayiste tunisien." },
        };

        var categories = new List<Categorie>
        {
            new() { Libelle = "Roman" },
            new() { Libelle = "Science-fiction" },
            new() { Libelle = "Policier" },
            new() { Libelle = "Histoire" },
            new() { Libelle = "Jeunesse" },
        };

        db.Auteurs.AddRange(auteurs);
        db.Categories.AddRange(categories);
        await db.SaveChangesAsync();

        // (titre, index auteur, index catégorie, année)
        var data = new (string Titre, int A, int C, int Annee)[]
        {
            ("Les Misérables", 0, 0, 1862), ("Notre-Dame de Paris", 0, 0, 1831), ("Quatrevingt-treize", 0, 3, 1874),
            ("L'Étranger", 1, 0, 1942), ("La Peste", 1, 0, 1947), ("La Chute", 1, 0, 1956),
            ("Le Crime de l'Orient-Express", 2, 2, 1934), ("Mort sur le Nil", 2, 2, 1937), ("Le Meurtre de Roger Ackroyd", 2, 2, 1926),
            ("Fondation", 3, 1, 1951), ("Les Robots", 3, 1, 1950), ("Fondation et Empire", 3, 1, 1952),
            ("Vingt mille lieues sous les mers", 4, 4, 1870), ("Le Tour du monde en quatre-vingts jours", 4, 4, 1872), ("Voyage au centre de la Terre", 4, 4, 1864),
            ("Germinal", 5, 0, 1885), ("Nana", 5, 0, 1880), ("L'Assommoir", 5, 0, 1877),
            ("Le Petit Prince", 6, 4, 1943), ("Vol de nuit", 6, 0, 1931), ("Terre des hommes", 6, 0, 1939),
            ("Dune", 7, 1, 1965), ("Le Messie de Dune", 7, 1, 1969), ("Les Enfants de Dune", 7, 1, 1976),
            ("L'Amour, la fantasia", 8, 0, 1985), ("La Soif", 8, 0, 1957), ("Femmes d'Alger dans leur appartement", 8, 0, 1980),
            ("La Statue de sel", 9, 0, 1953), ("Le Pharaon", 9, 0, 1988), ("Portrait du colonisé", 9, 3, 1957),
        };

        var livres = data.Select((d, i) =>
        {
            var exemplaires = 2 + i % 4; // 2 à 5
            return new Livre
            {
                Titre = d.Titre,
                Isbn = $"978{2000000000L + i * 7919L:D10}", // 13 caractères (ISBN fictifs)
                Resume = $"Résumé de « {d.Titre} ».",
                AnneePublication = d.Annee,
                NombreExemplaires = exemplaires,
                NombreDisponibles = exemplaires,
                AuteurId = auteurs[d.A].Id,
                CategorieId = categories[d.C].Id
            };
        });

        db.Livres.AddRange(livres);
        await db.SaveChangesAsync();
    }
}
