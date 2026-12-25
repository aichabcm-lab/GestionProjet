using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GestionProjet.Models;
using GestionProjet.Data;
using GestionProjet.Services;

[Authorize(Roles = "Admin,ProductOwner")]
public class UserStoriesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ProjetAccessService _accessService;

    public UserStoriesController(
        ApplicationDbContext context,
        ProjetAccessService accessService)
    {
        _context = context;
        _accessService = accessService;
    }

    // Liste des User Stories autorisées
    public async Task<IActionResult> Index()
    {
        var userStories = await _accessService
            .UserStoriesAutorisees(User)
            .Include(u => u.Feature)
            .ToListAsync();

        return View(userStories);
    }

    // Détails
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var userStory = await _accessService
            .UserStoriesAutorisees(User)
            .Include(u => u.Feature)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (userStory == null)
            return NotFound();

        return View(userStory);
    }

    // Formulaire d'ajout
    public IActionResult Create()
    {
        ChargerFeatures();

        return View(new UserStory());
    }

    // Ajouter une User Story
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Titre,Description,CriteresAcceptation,Priorite,Statut,FeatureId")]
        UserStory userStory)
    {
        await VerifierUserStory(userStory);

        if (ModelState.IsValid)
        {
            _context.UserStories.Add(userStory);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ChargerFeatures(userStory.FeatureId);

        return View(userStory);
    }

    // Formulaire de modification
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var userStory = await _accessService
            .UserStoriesAutorisees(User)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (userStory == null)
            return NotFound();

        ChargerFeatures(userStory.FeatureId);

        return View(userStory);
    }

    // Modifier une User Story
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Titre,Description,CriteresAcceptation,Priorite,Statut,FeatureId")]
        UserStory userStory)
    {
        if (id != userStory.Id)
            return NotFound();

        var ancienne = await _accessService
            .UserStoriesAutorisees(User)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (ancienne == null)
            return NotFound();

        await VerifierUserStory(userStory);

        // Empêcher le changement de la Feature associée
        if (ancienne.FeatureId != userStory.FeatureId)
        {
            ModelState.AddModelError("FeatureId",
                "La Feature associée à cette User Story ne peut pas être modifiée.");
        }

        if (ModelState.IsValid)
        {
            ancienne.Titre = userStory.Titre;
            ancienne.Description = userStory.Description;
            ancienne.CriteresAcceptation =
                userStory.CriteresAcceptation;
            ancienne.Priorite = userStory.Priorite;
            ancienne.Statut = userStory.Statut;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ChargerFeatures(userStory.FeatureId);

        return View(userStory);
    }

    // Confirmation de suppression
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var userStory = await _accessService
            .UserStoriesAutorisees(User)
            .Include(u => u.Feature)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (userStory == null)
            return NotFound();

        return View(userStory);
    }

    // Supprimer une User Story
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var userStory = await _accessService
            .UserStoriesAutorisees(User)
            .Include(u => u.Feature)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (userStory == null)
            return NotFound();

        // Vérifier les Work Items associés
        if (await _context.WorkItems
            .AnyAsync(w => w.UserStoryId == id))
        {
            ModelState.AddModelError("",
                "Cette User Story contient des Work Items.");

            return View("Delete", userStory);
        }

        try
        {
            _context.UserStories.Remove(userStory);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("",
                "Impossible de supprimer cette User Story.");

            return View("Delete", userStory);
        }
    }

    // Charger uniquement les Features autorisées
    private void ChargerFeatures(int? featureId = null)
    {
        ViewData["FeatureId"] = new SelectList(
            _accessService.FeaturesAutorisees(User)
                .OrderBy(f => f.Titre),
            "Id",
            "Titre",
            featureId);
    }

    // Vérifier les informations et les permissions
    private async Task VerifierUserStory(UserStory userStory)
    {
        if (!await _accessService.FeaturesAutorisees(User)
            .AnyAsync(f => f.Id == userStory.FeatureId))
        {
            ModelState.AddModelError("FeatureId",
                "Vous ne pouvez pas accéder à cette Feature.");
        }

        if (userStory.Priorite < 1 || userStory.Priorite > 3)
        {
            ModelState.AddModelError("Priorite",
                "Veuillez choisir une priorité valide.");
        }

        if (userStory.Statut != "Planifie" &&
            userStory.Statut != "EnCours" &&
            userStory.Statut != "Termine" &&
            userStory.Statut != "Annule")
        {
            ModelState.AddModelError("Statut",
                "Veuillez choisir un statut valide.");
        }
    }
}