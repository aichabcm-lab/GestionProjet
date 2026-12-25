using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GestionProjet.Models;
using GestionProjet.Data;
using GestionProjet.Services;

[Authorize(Roles = "Admin,ProductOwner")]
public class FeaturesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ProjetAccessService _accessService;

    public FeaturesController(
        ApplicationDbContext context,
        ProjetAccessService accessService)
    {
        _context = context;
        _accessService = accessService;
    }

    // Liste des Features autorisées
    public async Task<IActionResult> Index()
    {
        var features = await _accessService
            .FeaturesAutorisees(User)
            .Include(f => f.Epic)
            .ToListAsync();

        return View(features);
    }

    // Détails
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var feature = await _accessService
            .FeaturesAutorisees(User)
            .Include(f => f.Epic)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (feature == null)
            return NotFound();

        return View(feature);
    }

    // Formulaire d'ajout
    public IActionResult Create()
    {
        ChargerEpics();

        return View(new Feature());
    }

    // Ajouter une Feature
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Titre,Description,Statut,EpicId")] Feature feature)
    {
        await VerifierFeature(feature);

        if (ModelState.IsValid)
        {
            _context.Features.Add(feature);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ChargerEpics(feature.EpicId);

        return View(feature);
    }

    // Formulaire de modification
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var feature = await _accessService
            .FeaturesAutorisees(User)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (feature == null)
            return NotFound();

        ChargerEpics(feature.EpicId);

        return View(feature);
    }

    // Modifier une Feature
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Titre,Description,Statut,EpicId")] Feature feature)
    {
        if (id != feature.Id)
            return NotFound();

        var ancienneFeature = await _accessService
            .FeaturesAutorisees(User)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (ancienneFeature == null)
            return NotFound();

        await VerifierFeature(feature);

        // Empêcher le changement de l'Epic associé
        if (ancienneFeature.EpicId != feature.EpicId)
        {
            ModelState.AddModelError("EpicId",
                "L'Epic associé à cette Feature ne peut pas être modifié.");
        }

        if (ModelState.IsValid)
        {
            ancienneFeature.Titre = feature.Titre;
            ancienneFeature.Description = feature.Description;
            ancienneFeature.Statut = feature.Statut;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ChargerEpics(feature.EpicId);

        return View(feature);
    }

    // Confirmation de suppression
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var feature = await _accessService
            .FeaturesAutorisees(User)
            .Include(f => f.Epic)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (feature == null)
            return NotFound();

        return View(feature);
    }

    // Supprimer une Feature
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var feature = await _accessService
            .FeaturesAutorisees(User)
            .Include(f => f.Epic)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (feature == null)
            return NotFound();

        // Vérifier les User Stories associées
        if (await _context.UserStories
            .AnyAsync(u => u.FeatureId == id))
        {
            ModelState.AddModelError("",
                "Cette Feature contient des User Stories.");

            return View("Delete", feature);
        }

        try
        {
            _context.Features.Remove(feature);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("",
                "Impossible de supprimer cette Feature.");

            return View("Delete", feature);
        }
    }

    // Charger uniquement les Epics autorisés
    private void ChargerEpics(int? epicId = null)
    {
        ViewData["EpicId"] = new SelectList(
            _accessService.EpicsAutorises(User)
                .OrderBy(e => e.Titre),
            "Id",
            "Titre",
            epicId);
    }

    // Vérifier les informations et les permissions
    private async Task VerifierFeature(Feature feature)
    {
        if (!await _accessService.EpicsAutorises(User)
            .AnyAsync(e => e.Id == feature.EpicId))
        {
            ModelState.AddModelError("EpicId",
                "Vous ne pouvez pas accéder à cet Epic.");
        }

        if (feature.Statut != "Planifie" &&
            feature.Statut != "EnCours" &&
            feature.Statut != "Termine" &&
            feature.Statut != "Annule")
        {
            ModelState.AddModelError("Statut",
                "Veuillez choisir un statut valide.");
        }
    }
}