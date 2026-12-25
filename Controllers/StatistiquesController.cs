using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GestionProjet.Data;
using GestionProjet.Models;
using System.Diagnostics;

[Authorize(Roles = "Admin")]
public class StatistiquesController : Controller
{
    private readonly ApplicationDbContext _context;

    public StatistiquesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        // Optimisation des requêtes en lecture seule

        var projets = _context.Projets.AsNoTracking();

        var membres = _context.MembresProjet.AsNoTracking();

        var taches = _context.WorkItems.AsNoTracking();

        var utilisateurs = _context.Utilisateurs.AsNoTracking();

        var aujourdHui = DateTime.Today;


        // ==========================================
        // 1. NOMBRE DE MEMBRES PAR PROJET
        // Projection LINQ : éviter le problème N+1
        // ==========================================

        var requeteMembres = projets
            .OrderBy(p => p.Nom)
            .ThenBy(p => p.Id)
            .Select(p => new
            {
                p.Id,
                p.Nom,
                NombreMembres = p.Membres.Count()
            });


        // Afficher la requête SQL générée

        Debug.WriteLine("===== MEMBRES PAR PROJET =====");

        Debug.WriteLine(requeteMembres.ToQueryString());


        // Exécuter une seule requête SQL

        var listeMembres = await requeteMembres
            .ToListAsync();


        // ==========================================
        // 4. TÂCHES SANS DATE D'ÉCHÉANCE
        // Syntaxe LINQ : from, where, select
        // ==========================================

        var requeteSansEcheance =
            from t in taches
            where t.DateEcheance == null
            orderby t.Titre
            select t.Titre;


        // ==========================================
        // 5. TÂCHES EN RETARD
        // Syntaxe LINQ : from, where, select
        // ==========================================

        var requeteEnRetard =
            from t in taches
            where t.DateEcheance.HasValue
                && t.DateEcheance.Value < aujourdHui
                && t.Statut != "Termine"
                && t.Statut != "Annule"
            orderby t.DateEcheance
            select t.Titre;


        // Afficher les requêtes SQL

        Debug.WriteLine("===== TÂCHES SANS ÉCHÉANCE =====");

        Debug.WriteLine(requeteSansEcheance.ToQueryString());

        Debug.WriteLine("===== TÂCHES EN RETARD =====");

        Debug.WriteLine(requeteEnRetard.ToQueryString());


        // ==========================================
        // CONSTRUCTION DES STATISTIQUES
        // ==========================================

        var statistiques = new StatistiquesViewModel
        {
            // 1. Nombre de membres par projet

            NomsProjets = listeMembres
                .ToDictionary(p => p.Id, p => p.Nom),

            MembresParProjet = listeMembres
                .ToDictionary(
                    p => p.Id,
                    p => p.NombreMembres),


            // 2. Nombre total de membres

            TotalMembres = await membres.CountAsync(),


            // 3. Projet le plus récent

            ProjetPlusRecent = await projets
                .OrderByDescending(p => p.DateDebut)
                .ThenBy(p => p.Id)
                .Select(p => p.Nom)
                .FirstOrDefaultAsync(),


            // 4. Tâches sans date d'échéance

            TachesSansEcheance = await requeteSansEcheance
                .ToListAsync(),


            // 5. Tâches en retard

            TachesEnRetard = await requeteEnRetard
                .ToListAsync(),


            // 6. Projets sans membres

            ProjetsSansMembres = await projets
                .Where(p => !p.Membres.Any())
                .OrderBy(p => p.Nom)
                .Select(p => p.Nom)
                .ToListAsync(),


            // 7. Projet ayant le plus de membres

            ProjetPlusDeMembres = listeMembres
                .OrderByDescending(p => p.NombreMembres)
                .ThenBy(p => p.Id)
                .Select(p => p.Nom)
                .FirstOrDefault(),


            // 8. Vérifier l'existence de bugs

            ExisteBug = await taches
                .AnyAsync(t => t.Type == "Bug"),


            // 9. Initiales des utilisateurs

            InitialesUtilisateurs = await utilisateurs
                .Where(u =>
                    u.Prenom != null &&
                    u.Nom != null &&
                    u.Prenom.Trim() != "" &&
                    u.Nom.Trim() != "")
                .Select(u =>
                    u.Prenom.Trim().Substring(0, 1) +
                    u.Nom.Trim().Substring(0, 1))
                .OrderBy(i => i)
                .ToListAsync(),


            // 10. Nombre de projets par année

            ProjetsParAnnee = await projets
                .GroupBy(p => p.DateDebut.Year)
                .Select(g => new
                {
                    Annee = g.Key,
                    Nombre = g.Count()
                })
                .OrderBy(g => g.Annee)
                .ToDictionaryAsync(
                    g => g.Annee,
                    g => g.Nombre)
        };


        return View(statistiques);
    }
}