using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GestionProjet.Models;
using GestionProjet.Data;
using GestionProjet.Services;

[Authorize(Roles = "Admin,ProductOwner")]
public class EpicsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ProjetAccessService _accessService;

    public EpicsController(
        ApplicationDbContext context,
        ProjetAccessService accessService)
    {
        _context = context;
        _accessService = accessService;
    }

    // Liste des Epics autorisés
    public async Task<IActionResult> Index()
    {
        var epics = await _accessService
            .EpicsAutorises(User)
            .Include(e => e.Projet)
            .ToListAsync();

        return View(epics);
    }

    // Détails
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var epic = await _accessService
            .EpicsAutorises(User)
            .Include(e => e.Projet)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (epic == null)
            return NotFound();

        return View(epic);
    }

    // Formulaire d'ajout
    public IActionResult Create()
    {
        ChargerProjets();

        return View(new Epic());
    }

    // Ajouter un Epic
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Titre,Description,Statut,ProjetId")] Epic epic)
    {
        await VerifierEpic(epic);

        if (ModelState.IsValid)
        {
            _context.Epics.Add(epic);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ChargerProjets(epic.ProjetId);

        return View(epic);
    }

    // Formulaire de modification
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var epic = await _accessService
            .EpicsAutorises(User)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (epic == null)
            return NotFound();

        ChargerProjets(epic.ProjetId);

        return View(epic);
    }

    // Modifier un Epic
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Titre,Description,Statut,ProjetId")] Epic epic)
    {
        if (id != epic.Id)
            return NotFound();

        var ancienEpic = await _accessService
            .EpicsAutorises(User)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (ancienEpic == null)
            return NotFound();

        await VerifierEpic(epic);

        // Empêcher le déplacement vers un autre projet
        if (ancienEpic.ProjetId != epic.ProjetId)
        {
            ModelState.AddModelError("ProjetId",
                "Le projet associé à cet Epic ne peut pas être modifié.");
        }

        if (ModelState.IsValid)
        {
            ancienEpic.Titre = epic.Titre;
            ancienEpic.Description = epic.Description;
            ancienEpic.Statut = epic.Statut;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ChargerProjets(epic.ProjetId);

        return View(epic);
    }

    // Confirmation de suppression
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var epic = await _accessService
            .EpicsAutorises(User)
            .Include(e => e.Projet)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (epic == null)
            return NotFound();

        return View(epic);
    }

    // Supprimer un Epic
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var epic = await _accessService
            .EpicsAutorises(User)
            .Include(e => e.Projet)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (epic == null)
            return NotFound();

        if (await _context.Features
            .AnyAsync(f => f.EpicId == id))
        {
            ModelState.AddModelError("",
                "Impossible de supprimer un Epic contenant des Features.");

            return View("Delete", epic);
        }

        try
        {
            _context.Epics.Remove(epic);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("",
                "Impossible de supprimer cet Epic.");

            return View("Delete", epic);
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
    private async Task VerifierEpic(Epic epic)
    {
        if (!await _accessService.PeutAccederAsync(
            User, epic.ProjetId))
        {
            ModelState.AddModelError("ProjetId",
                "Vous ne pouvez pas accéder à ce projet.");
        }

        if (epic.Statut != "Planifie" &&
            epic.Statut != "EnCours" &&
            epic.Statut != "Termine" &&
            epic.Statut != "Annule")
        {
            ModelState.AddModelError("Statut",
                "Veuillez choisir un statut valide.");
        }
    }
}