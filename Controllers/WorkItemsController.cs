using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GestionProjet.Models;
using GestionProjet.Data;
using GestionProjet.Services;

[Authorize(Roles = "Admin,ScrumMaster,Developpeur")]
public class WorkItemsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ProjetAccessService _accessService;

    public WorkItemsController(
        ApplicationDbContext context,
        ProjetAccessService accessService)
    {
        _context = context;
        _accessService = accessService;
    }

    // Récupérer les tâches autorisées
    private IQueryable<WorkItem> AvecRelations()
    {
        return _accessService.WorkItemsAutorises(User)
            .Include(w => w.UserStory)
            .Include(w => w.Sprint)
            .Include(w => w.Projet);
    }

    // Liste des tâches
    public async Task<IActionResult> Index()
    {
        return View(await AvecRelations().ToListAsync());
    }

    // Détails
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var workItem = await AvecRelations()
            .FirstOrDefaultAsync(w => w.Id == id);

        if (workItem == null)
            return NotFound();

        return View(workItem);
    }

    // Formulaire d'ajout
    public IActionResult Create()
    {
        ChargerListes();

        return View(new WorkItem());
    }

    // Ajouter une tâche
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Titre,Description,Type,Statut,DateEcheance,UserStoryId,SprintId,ProjetId")]
        WorkItem workItem)
    {
        await VerifierWorkItem(workItem);

        if (ModelState.IsValid)
        {
            _context.WorkItems.Add(workItem);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ChargerListes(workItem);

        return View(workItem);
    }

    // Formulaire de modification
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var workItem = await AvecRelations()
            .FirstOrDefaultAsync(w => w.Id == id);

        if (workItem == null)
            return NotFound();

        ChargerListes(workItem);

        return View(workItem);
    }

    // Modifier une tâche
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Titre,Description,Type,Statut,DateEcheance,UserStoryId,SprintId,ProjetId")]
        WorkItem workItem)
    {
        if (id != workItem.Id)
            return NotFound();

        var ancien = await AvecRelations()
            .FirstOrDefaultAsync(w => w.Id == id);

        if (ancien == null)
            return NotFound();

        await VerifierWorkItem(workItem);

        // Empêcher le changement de User Story
        if (ancien.UserStoryId != workItem.UserStoryId)
        {
            ModelState.AddModelError("UserStoryId",
                "La User Story associée ne peut pas être modifiée.");
        }

        if (ModelState.IsValid)
        {
            ancien.Titre = workItem.Titre;
            ancien.Description = workItem.Description;
            ancien.Type = workItem.Type;
            ancien.Statut = workItem.Statut;
            ancien.DateEcheance = workItem.DateEcheance;
            ancien.SprintId = workItem.SprintId;
            ancien.ProjetId = workItem.ProjetId;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ChargerListes(workItem);

        return View(workItem);
    }

    // Confirmation de suppression
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var workItem = await AvecRelations()
            .FirstOrDefaultAsync(w => w.Id == id);

        if (workItem == null)
            return NotFound();

        return View(workItem);
    }

    // Supprimer une tâche
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var workItem = await AvecRelations()
            .FirstOrDefaultAsync(w => w.Id == id);

        if (workItem == null)
            return NotFound();

        if (await _context.Commentaires
            .AnyAsync(c => c.WorkItemId == id))
        {
            ModelState.AddModelError("",
                "Cette tâche contient des commentaires.");

            return View("Delete", workItem);
        }

        try
        {
            _context.WorkItems.Remove(workItem);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("",
                "Impossible de supprimer cette tâche.");

            return View("Delete", workItem);
        }
    }

    // Charger les listes déroulantes autorisées
    private void ChargerListes(WorkItem? workItem = null)
    {
        ViewData["UserStoryId"] = new SelectList(
            _accessService.UserStoriesAutorisees(User)
                .OrderBy(u => u.Titre),
            "Id",
            "Titre",
            workItem?.UserStoryId);

        ViewData["SprintId"] = new SelectList(
            _accessService.SprintsAutorises(User)
                .OrderBy(s => s.Nom),
            "Id",
            "Nom",
            workItem?.SprintId);

        ViewData["ProjetId"] = new SelectList(
            _accessService.ProjetsAutorises(User)
                .OrderBy(p => p.Nom),
            "Id",
            "Nom",
            workItem?.ProjetId);
    }

    // Vérifier les informations et les permissions
    private async Task VerifierWorkItem(WorkItem workItem)
    {
        var userStory = await _accessService
            .UserStoriesAutorisees(User)
            .Include(u => u.Feature)
                .ThenInclude(f => f!.Epic)
            .FirstOrDefaultAsync(
                u => u.Id == workItem.UserStoryId);

        var sprint = await _accessService
            .SprintsAutorises(User)
            .FirstOrDefaultAsync(
                s => s.Id == workItem.SprintId);

        if (userStory == null)
        {
            ModelState.AddModelError("UserStoryId",
                "Veuillez choisir une User Story autorisée.");
        }

        if (sprint == null)
        {
            ModelState.AddModelError("SprintId",
                "Veuillez choisir un Sprint autorisé.");
        }

        // Récupérer le projet de la User Story
        int? projetId = userStory?.Feature?.Epic?.ProjetId;

        if (userStory != null && !projetId.HasValue)
        {
            ModelState.AddModelError("UserStoryId",
                "Impossible de déterminer le projet associé.");
        }

        // Vérifier la cohérence du Sprint
        if (projetId.HasValue && sprint != null &&
            sprint.ProjetId != projetId.Value)
        {
            ModelState.AddModelError("SprintId",
                "Le Sprint doit appartenir au même projet que la User Story.");
        }

        // Vérifier le projet sélectionné
        if (projetId.HasValue)
        {
            if (workItem.ProjetId.HasValue &&
                workItem.ProjetId.Value != projetId.Value)
            {
                ModelState.AddModelError("ProjetId",
                    "Le projet doit correspondre à celui de la User Story.");
            }
            else
            {
                workItem.ProjetId = projetId.Value;
            }
        }

        // Vérifier le type
        if (workItem.Type != "Tache" &&
            workItem.Type != "Bug" &&
            workItem.Type != "Amelioration")
        {
            ModelState.AddModelError("Type",
                "Veuillez choisir un type valide.");
        }

        // Vérifier le statut
        if (workItem.Statut != "Planifie" &&
            workItem.Statut != "EnCours" &&
            workItem.Statut != "Termine" &&
            workItem.Statut != "Annule")
        {
            ModelState.AddModelError("Statut",
                "Veuillez choisir un statut valide.");
        }
    }
}