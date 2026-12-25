using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GestionProjet.Models;
using GestionProjet.Data;
using GestionProjet.Services;

[Authorize(Roles = "Admin,ScrumMaster")]
public class MembreProjetsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ProjetAccessService _accessService;

    public MembreProjetsController(
        ApplicationDbContext context,
        ProjetAccessService accessService)
    {
        _context = context;
        _accessService = accessService;
    }

    // Récupérer les membres autorisés
    private IQueryable<MembreProjet> AvecRelations()
    {
        return _accessService.MembresAutorises(User)
            .Include(m => m.Utilisateur)
            .Include(m => m.Projet);
    }

    // Liste des membres
    public async Task<IActionResult> Index()
    {
        return View(await AvecRelations().ToListAsync());
    }

    // Détails
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var membre = await AvecRelations()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (membre == null)
            return NotFound();

        return View(membre);
    }

    // Formulaire d'ajout
    public IActionResult Create()
    {
        ChargerListes();

        return View(new MembreProjet());
    }

    // Ajouter un membre
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("RoleDansProjet,UtilisateurId,ProjetId")]
        MembreProjet membre)
    {
        await VerifierMembre(membre);

        if (ModelState.IsValid)
        {
            membre.DateAjout = DateTime.Now;

            _context.MembresProjet.Add(membre);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ChargerListes(
            membre.UtilisateurId,
            membre.ProjetId);

        return View(membre);
    }

    // Formulaire de modification
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var membre = await AvecRelations()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (membre == null)
            return NotFound();

        ChargerListes(
            membre.UtilisateurId,
            membre.ProjetId);

        return View(membre);
    }

    // Modifier un membre
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,RoleDansProjet,UtilisateurId,ProjetId")]
        MembreProjet membre)
    {
        if (id != membre.Id)
            return NotFound();

        var ancienMembre = await AvecRelations()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (ancienMembre == null)
            return NotFound();

        await VerifierMembre(membre);

        // Empêcher le changement du projet
        if (ancienMembre.ProjetId != membre.ProjetId)
        {
            ModelState.AddModelError("ProjetId",
                "Le projet associé ne peut pas être modifié.");
        }

        // Empêcher le changement de l'utilisateur
        if (ancienMembre.UtilisateurId != membre.UtilisateurId)
        {
            ModelState.AddModelError("UtilisateurId",
                "L'utilisateur associé ne peut pas être modifié.");
        }

        if (ModelState.IsValid)
        {
            ancienMembre.RoleDansProjet =
                membre.RoleDansProjet;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ChargerListes(
            membre.UtilisateurId,
            membre.ProjetId);

        return View(membre);
    }

    // Confirmation de suppression
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var membre = await AvecRelations()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (membre == null)
            return NotFound();

        return View(membre);
    }

    // Supprimer un membre
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var membre = await AvecRelations()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (membre == null)
            return NotFound();

        // Empêcher le Scrum Master de se retirer
        // lui-même du projet
        if (!User.IsInRole("Admin") &&
            membre.UtilisateurId ==
                _accessService.UtilisateurId(User))
        {
            ModelState.AddModelError("",
                "Vous ne pouvez pas vous retirer vous-même du projet.");

            return View("Delete", membre);
        }

        try
        {
            _context.MembresProjet.Remove(membre);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("",
                "Impossible de supprimer ce membre.");

            return View("Delete", membre);
        }
    }

    // Charger les listes déroulantes
    private void ChargerListes(
        int? utilisateurId = null,
        int? projetId = null)
    {
        var utilisateurs = _context.Utilisateurs
            .Where(u =>
                u.Role == "ProductOwner" ||
                u.Role == "ScrumMaster" ||
                u.Role == "Developpeur")
            .OrderBy(u => u.Nom)
            .Select(u => new
            {
                u.Id,
                NomComplet = u.Nom + " " + u.Prenom
            })
            .ToList();

        ViewData["UtilisateurId"] = new SelectList(
            utilisateurs,
            "Id",
            "NomComplet",
            utilisateurId);

        ViewData["ProjetId"] = new SelectList(
            _accessService.ProjetsAutorises(User)
                .OrderBy(p => p.Nom),
            "Id",
            "Nom",
            projetId);
    }

    // Vérifier les affectations et les permissions
    private async Task VerifierMembre(MembreProjet membre)
    {
        // Vérifier le rôle
        if (membre.RoleDansProjet != "ProductOwner" &&
            membre.RoleDansProjet != "ScrumMaster" &&
            membre.RoleDansProjet != "Developpeur")
        {
            ModelState.AddModelError("RoleDansProjet",
                "Veuillez choisir un rôle valide.");
        }

        // Vérifier l'utilisateur
        var utilisateur = await _context.Utilisateurs
            .FirstOrDefaultAsync(
                u => u.Id == membre.UtilisateurId);

        if (utilisateur == null)
        {
            ModelState.AddModelError("UtilisateurId",
                "Veuillez choisir un utilisateur valide.");
        }
        else
        {
            // Vérifier la cohérence des rôles
            if (utilisateur.Role != membre.RoleDansProjet)
            {
                ModelState.AddModelError("RoleDansProjet",
                    "Le rôle dans le projet doit correspondre au rôle de l'utilisateur.");
            }
        }

        // Vérifier les permissions sur le projet
        if (!await _accessService.PeutAccederAsync(
            User, membre.ProjetId))
        {
            ModelState.AddModelError("ProjetId",
                "Vous ne pouvez pas accéder à ce projet.");
        }

        // Vérifier les doublons
        bool existe = await _context.MembresProjet
            .AnyAsync(m =>
                m.UtilisateurId == membre.UtilisateurId &&
                m.ProjetId == membre.ProjetId &&
                m.Id != membre.Id);

        if (existe)
        {
            ModelState.AddModelError("",
                "Cet utilisateur est déjà membre de ce projet.");
        }
    }
}