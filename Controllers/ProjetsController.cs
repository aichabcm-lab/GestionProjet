using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using GestionProjet.Models;
using GestionProjet.Data;

[Authorize]
public class ProjetsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ProjetsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Récupérer l'identifiant de l'utilisateur connecté
    private int UtilisateurConnecte()
    {
        return int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out int id) ? id : 0;
    }

    // Récupérer les projets autorisés
    private IQueryable<Projet> ProjetsAutorises()
    {
        if (User.IsInRole("Admin"))
        {
            return _context.Projets;
        }

        int utilisateurId = UtilisateurConnecte();

        if (utilisateurId <= 0)
        {
            return _context.Projets.Where(p => false);
        }

        return _context.Projets.Where(p =>
            p.Membres.Any(m =>
                m.UtilisateurId == utilisateurId));
    }


    // ==========================================
    // TD6 : RECHERCHE, FILTRE, TRI ET PAGINATION
    // ==========================================

    public async Task<IActionResult> Index(
        string? recherche,
        string? statut,
        string? tri,
        int page = 1)
    {
        const int parPage = 3;

        // Construire la requête sans l'exécuter
        IQueryable<Projet> requete = ProjetsAutorises()
            .AsNoTracking();


        // 1. RECHERCHE

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            recherche = recherche.Trim();

            requete = requete.Where(p =>
                p.Nom.Contains(recherche) ||
                (p.Description != null &&
                 p.Description.Contains(recherche)));
        }


        // 2. FILTRAGE PAR STATUT

        if (!string.IsNullOrWhiteSpace(statut))
        {
            requete = requete.Where(p =>
                p.Statut == statut);
        }


        // 3. TRI

        requete = tri switch
        {
            "nom_desc" => requete
                .OrderByDescending(p => p.Nom)
                .ThenBy(p => p.Id),

            "date" => requete
                .OrderBy(p => p.DateDebut)
                .ThenBy(p => p.Id),

            "date_desc" => requete
                .OrderByDescending(p => p.DateDebut)
                .ThenBy(p => p.Id),

            "fin" => requete
                .OrderBy(p => p.DateFin)
                .ThenBy(p => p.Id),

            "fin_desc" => requete
                .OrderByDescending(p => p.DateFin)
                .ThenBy(p => p.Id),

            "statut" => requete
                .OrderBy(p => p.Statut)
                .ThenBy(p => p.Nom)
                .ThenBy(p => p.Id),

            _ => requete
                .OrderBy(p => p.Nom)
                .ThenBy(p => p.Id)
        };


        // 4. COMPTER LES RÉSULTATS

        var total = await requete.CountAsync();

        int nbPages = Math.Max(1,
            (int)Math.Ceiling(total / (double)parPage));

        page = Math.Clamp(page, 1, nbPages);


        // 5. TRANSMETTRE LES INFORMATIONS À LA VUE

        ViewBag.Total = total;

        ViewBag.NbPages = nbPages;

        ViewBag.Page = page;

        ViewBag.Recherche = recherche;

        ViewBag.Statut = statut;

        ViewBag.Tri = tri;


        // 6. PAGINATION

        var projets = await requete
            .Skip((page - 1) * parPage)
            .Take(parPage)
            .ToListAsync();

        return View(projets);
    }


    // ==========================================
    // AFFICHER LES DÉTAILS
    // ==========================================

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var projet = await ProjetsAutorises()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (projet == null)
        {
            return NotFound();
        }

        return View(projet);
    }


    // ==========================================
    // FORMULAIRE DE CRÉATION
    // ==========================================

    [Authorize(Roles = "Admin,ProductOwner")]
    public IActionResult Create()
    {
        return View(new Projet());
    }


    // ==========================================
    // CRÉER UN PROJET
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,ProductOwner")]
    public async Task<IActionResult> Create(
        [Bind("Nom,Description,DateDebut,DateFin,Statut")]
        Projet projet)
    {
        if (projet.DateFin < projet.DateDebut)
        {
            ModelState.AddModelError("DateFin",
                "La date de fin doit être supérieure ou égale à la date de début.");
        }

        if (ModelState.IsValid)
        {
            int utilisateurId = UtilisateurConnecte();

            if (!await _context.Utilisateurs
                .AnyAsync(u => u.Id == utilisateurId))
            {
                return Forbid();
            }

            using var transaction = await _context.Database
                .BeginTransactionAsync();

            _context.Projets.Add(projet);

            await _context.SaveChangesAsync();


            // Ajouter automatiquement le Product Owner

            if (User.IsInRole("ProductOwner"))
            {
                var membre = new MembreProjet
                {
                    ProjetId = projet.Id,

                    UtilisateurId = utilisateurId,

                    RoleDansProjet = "ProductOwner",

                    DateAjout = DateTime.Now
                };

                _context.MembresProjet.Add(membre);

                await _context.SaveChangesAsync();
            }

            await transaction.CommitAsync();

            return RedirectToAction(nameof(Index));
        }

        return View(projet);
    }


    // ==========================================
    // FORMULAIRE DE MODIFICATION
    // ==========================================

    [Authorize(Roles = "Admin,ProductOwner")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var projet = await ProjetsAutorises()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (projet == null)
        {
            return NotFound();
        }

        return View(projet);
    }


    // ==========================================
    // MODIFIER UN PROJET
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,ProductOwner")]
    public async Task<IActionResult> Edit(
        int? id,
        [Bind("Id,Nom,Description,DateDebut,DateFin,Statut")]
        Projet projet)
    {
        if (id != projet.Id)
        {
            return NotFound();
        }

        var ancienProjet = await ProjetsAutorises()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (ancienProjet == null)
        {
            return NotFound();
        }

        if (projet.DateFin < projet.DateDebut)
        {
            ModelState.AddModelError("DateFin",
                "La date de fin doit être supérieure ou égale à la date de début.");
        }

        if (ModelState.IsValid)
        {
            ancienProjet.Nom = projet.Nom;

            ancienProjet.Description = projet.Description;

            ancienProjet.DateDebut = projet.DateDebut;

            ancienProjet.DateFin = projet.DateFin;

            ancienProjet.Statut = projet.Statut;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        return View(projet);
    }


    // ==========================================
    // CONFIRMATION DE SUPPRESSION
    // ==========================================

    [Authorize(Roles = "Admin,ProductOwner")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var projet = await ProjetsAutorises()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (projet == null)
        {
            return NotFound();
        }

        return View(projet);
    }


    // ==========================================
    // SUPPRIMER UN PROJET
    // ==========================================

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,ProductOwner")]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var projet = await ProjetsAutorises()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (projet == null)
        {
            return NotFound();
        }

        try
        {
            _context.Projets.Remove(projet);

            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("",
                "Impossible de supprimer ce projet car il contient des éléments associés.");

            return View("Delete", projet);
        }

        return RedirectToAction(nameof(Index));
    }
}