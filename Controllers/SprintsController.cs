using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GestionProjet.Models;
using GestionProjet.Data;
using GestionProjet.Services;

[Authorize(Roles = "Admin,ScrumMaster")]
public class SprintsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ProjetAccessService _accessService;

    public SprintsController(
        ApplicationDbContext context,
        ProjetAccessService accessService)
    {
        _context = context;
        _accessService = accessService;
    }

    // Liste des Sprints autorisés
    public async Task<IActionResult> Index()
    {
        var sprints = await _accessService
            .SprintsAutorises(User)
            .Include(s => s.Projet)
            .ToListAsync();

        return View(sprints);
    }

    // Détails
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var sprint = await _accessService
            .SprintsAutorises(User)
            .Include(s => s.Projet)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (sprint == null)
            return NotFound();

        return View(sprint);
    }

    // Formulaire de création
    public IActionResult Create()
    {
        ChargerProjets();

        return View(new Sprint());
    }

    // Ajouter un Sprint
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Nom,Objectif,DateDebut,DateFin,Statut,ProjetId")]
        Sprint sprint)
    {
        await VerifierSprint(sprint);

        if (ModelState.IsValid)
        {
            _context.Sprints.Add(sprint);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ChargerProjets(sprint.ProjetId);

        return View(sprint);
    }

    // Formulaire de modification
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var sprint = await _accessService
            .SprintsAutorises(User)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (sprint == null)
            return NotFound();

        ChargerProjets(sprint.ProjetId);

        return View(sprint);
    }

    // Modifier un Sprint
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Nom,Objectif,DateDebut,DateFin,Statut,ProjetId")]
        Sprint sprint)
    {
        if (id != sprint.Id)
            return NotFound();

        var ancien = await _accessService
            .SprintsAutorises(User)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (ancien == null)
            return NotFound();

        await VerifierSprint(sprint);

        // Empêcher le changement du projet associé
        if (ancien.ProjetId != sprint.ProjetId)
        {
            ModelState.AddModelError("ProjetId",
                "Le projet associé à ce Sprint ne peut pas être modifié.");
        }

        if (ModelState.IsValid)
        {
            ancien.Nom = sprint.Nom;
            ancien.Objectif = sprint.Objectif;
            ancien.DateDebut = sprint.DateDebut;
            ancien.DateFin = sprint.DateFin;
            ancien.Statut = sprint.Statut;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ChargerProjets(sprint.ProjetId);

        return View(sprint);
    }

    // Confirmation de suppression
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var sprint = await _accessService
            .SprintsAutorises(User)
            .Include(s => s.Projet)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (sprint == null)
            return NotFound();

        return View(sprint);
    }

    // Supprimer un Sprint
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sprint = await _accessService
            .SprintsAutorises(User)
            .Include(s => s.Projet)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (sprint == null)
            return NotFound();

        // Vérifier les tâches associées
        if (await _context.WorkItems.AnyAsync(
            w => w.SprintId == id))
        {
            ModelState.AddModelError("",
                "Ce Sprint contient des tâches.");

            return View("Delete", sprint);
        }

        try
        {
            _context.Sprints.Remove(sprint);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("",
                "Impossible de supprimer ce Sprint.");

            return View("Delete", sprint);
        }
    }

    // Charger uniquement les projets autorisés
    private void ChargerProjets(int? projetId = null)
    {
        ViewData["ProjetId"] = new SelectList(
            _accessService.ProjetsAutorises(User)
                .OrderBy(p => p.Nom),
            "Id",
            "Nom",
            projetId);
    }

    // Vérifier les informations et les permissions
    private async Task VerifierSprint(Sprint sprint)
    {
        if (sprint.DateFin < sprint.DateDebut)
        {
            ModelState.AddModelError("DateFin",
                "La date de fin doit être supérieure ou égale à la date de début.");
        }

        if (!await _accessService.PeutAccederAsync(
            User, sprint.ProjetId))
        {
            ModelState.AddModelError("ProjetId",
                "Vous ne pouvez pas accéder à ce projet.");
        }

        if (sprint.Statut != "Planifie" &&
            sprint.Statut != "EnCours" &&
            sprint.Statut != "Termine" &&
            sprint.Statut != "Annule")
        {
            ModelState.AddModelError("Statut",
                "Veuillez choisir un statut valide.");
        }
    }
}