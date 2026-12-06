
using MediaLib.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Data;

public class MediaLibDbContext(DbContextOptions<MediaLibDbContext> options)
    : IdentityDbContext<Utilisateur>(options)
{
    public DbSet<Livre> Livres => Set<Livre>();
    public DbSet<Auteur> Auteurs => Set<Auteur>();
    public DbSet<Categorie> Categories => Set<Categorie>();
    public DbSet<Emprunt> Emprunts => Set<Emprunt>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Utilisateur>(e =>
        {
            e.Property(u => u.Nom).HasMaxLength(100);
            e.Property(u => u.Prenom).HasMaxLength(100);
        });

        builder.Entity<Auteur>(e =>
        {
            e.Property(a => a.Nom).HasMaxLength(100).IsRequired();
            e.Property(a => a.Prenom).HasMaxLength(100).IsRequired();
        });

        builder.Entity<Categorie>(e =>
        {
            e.Property(c => c.Libelle).HasMaxLength(100).IsRequired();
            e.HasIndex(c => c.Libelle).IsUnique();
        });

        builder.Entity<Livre>(e =>
        {
            e.Property(l => l.Titre).HasMaxLength(250).IsRequired();
            e.Property(l => l.Isbn).HasMaxLength(13).IsRequired();
            e.HasIndex(l => l.Isbn).IsUnique();

            e.HasOne(l => l.Auteur).WithMany(a => a.Livres)
                .HasForeignKey(l => l.AuteurId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(l => l.Categorie).WithMany(c => c.Livres)
                .HasForeignKey(l => l.CategorieId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Emprunt>(e =>
        {
            e.Ignore(x => x.EnCours);
            e.Ignore(x => x.EnRetard);

            e.HasOne(x => x.Livre).WithMany(l => l.Emprunts)
                .HasForeignKey(x => x.LivreId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Utilisateur).WithMany(u => u.Emprunts)
                .HasForeignKey(x => x.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configuration de RefreshToken
        builder.Entity<RefreshToken>(e =>
        {
            e.Ignore(x => x.EstActif);
            e.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.TokenHash).IsUnique();

            e.HasOne(x => x.Utilisateur).WithMany()
                .HasForeignKey(x => x.UtilisateurId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
