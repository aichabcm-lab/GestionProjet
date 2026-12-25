using Microsoft.EntityFrameworkCore;
using GestionProjet.Models;

namespace GestionProjet.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Utilisateur> Utilisateurs { get; set; }
    public DbSet<Projet> Projets { get; set; }
    public DbSet<MembreProjet> MembresProjet { get; set; }
    public DbSet<Epic> Epics { get; set; }
    public DbSet<Feature> Features { get; set; }
    public DbSet<UserStory> UserStories { get; set; }
    public DbSet<WorkItem> WorkItems { get; set; }
    public DbSet<Sprint> Sprints { get; set; }
    public DbSet<Commentaire> Commentaires { get; set; }

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Noms des tables SQL Server
        modelBuilder.Entity<Utilisateur>().ToTable("Utilisateur");
        modelBuilder.Entity<Projet>().ToTable("Projet");
        modelBuilder.Entity<MembreProjet>().ToTable("MembreProjet");
        modelBuilder.Entity<Epic>().ToTable("Epic");
        modelBuilder.Entity<Feature>().ToTable("Feature");
        modelBuilder.Entity<UserStory>().ToTable("UserStory");
        modelBuilder.Entity<WorkItem>().ToTable("WorkItem");
        modelBuilder.Entity<Sprint>().ToTable("Sprint");
        modelBuilder.Entity<Commentaire>().ToTable("Commentaire");

        // Utilisateur - MembreProjet
        modelBuilder.Entity<MembreProjet>()
            .HasOne(m => m.Utilisateur)
            .WithMany(u => u.Projets)
            .HasForeignKey(m => m.UtilisateurId)
            .OnDelete(DeleteBehavior.NoAction);

        // Projet - MembreProjet
        modelBuilder.Entity<MembreProjet>()
            .HasOne(m => m.Projet)
            .WithMany(p => p.Membres)
            .HasForeignKey(m => m.ProjetId)
            .OnDelete(DeleteBehavior.NoAction);

        // Projet - Epic
        modelBuilder.Entity<Epic>()
            .HasOne(e => e.Projet)
            .WithMany(p => p.Epics)
            .HasForeignKey(e => e.ProjetId)
            .OnDelete(DeleteBehavior.NoAction);

        // Epic - Feature
        modelBuilder.Entity<Feature>()
            .HasOne(f => f.Epic)
            .WithMany(e => e.Features)
            .HasForeignKey(f => f.EpicId)
            .OnDelete(DeleteBehavior.NoAction);

        // Feature - UserStory
        modelBuilder.Entity<UserStory>()
            .HasOne(u => u.Feature)
            .WithMany(f => f.UserStories)
            .HasForeignKey(u => u.FeatureId)
            .OnDelete(DeleteBehavior.NoAction);

        // UserStory - WorkItem
        modelBuilder.Entity<WorkItem>()
            .HasOne(w => w.UserStory)
            .WithMany(u => u.WorkItems)
            .HasForeignKey(w => w.UserStoryId)
            .OnDelete(DeleteBehavior.NoAction);

        // Projet - Sprint
        modelBuilder.Entity<Sprint>()
            .HasOne(s => s.Projet)
            .WithMany()
            .HasForeignKey(s => s.ProjetId)
            .OnDelete(DeleteBehavior.NoAction);

        // Sprint - WorkItem
        modelBuilder.Entity<WorkItem>()
            .HasOne(w => w.Sprint)
            .WithMany(s => s.WorkItems)
            .HasForeignKey(w => w.SprintId)
            .OnDelete(DeleteBehavior.NoAction);

        // Projet - WorkItem
        modelBuilder.Entity<WorkItem>()
            .HasOne(w => w.Projet)
            .WithMany()
            .HasForeignKey(w => w.ProjetId)
            .OnDelete(DeleteBehavior.NoAction);

        // Utilisateur - Commentaire
        modelBuilder.Entity<Commentaire>()
            .HasOne(c => c.Utilisateur)
            .WithMany()
            .HasForeignKey(c => c.IdUtilisateur)
            .OnDelete(DeleteBehavior.NoAction);

        // WorkItem - Commentaire
        modelBuilder.Entity<Commentaire>()
            .HasOne(c => c.WorkItem)
            .WithMany(w => w.Commentaires)
            .HasForeignKey(c => c.WorkItemId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}