using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using GestionProjet.Models;
using GestionProjet.Data;
using GestionProjet.Services;

[Authorize]
public class CommentairesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ProjetAccessService _accessService;

    public CommentairesController(
        ApplicationDbContext context,
        ProjetAccessService accessService)
    {
        _context = context;
        _accessService = accessService;
    }

    // Récupérer les commentaires autorisés
    private IQueryable<Commentaire> AvecRelations()
    {
        return _accessService.CommentairesAutorises(User)
            .Include(c => c.Utilisateur)
            .Include(c => c.WorkItem);
    }

    // Afficher les commentaires
    public async Task<IActionResult> Index()
    {
        var commentaires = await AvecRelations()
            .OrderByDescending(c => c.DateCreation)
            .ToListAsync();

        return View(commentaires);
    }

    // Afficher les détails
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var commentaire = await AvecRelations()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (commentaire == null)
            return NotFound();

        return View(commentaire);
    }

    // Formulaire de création
    public IActionResult Create()
    {
        ChargerTaches();

        return View(new Commentaire());
    }

    // Ajouter un commentaire
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Contenu,WorkItemId")] Commentaire commentaire)
    {
        var idUtilisateur = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(idUtilisateur, out int utilisateurId))
            return Challenge();

        if (!await _context.Utilisateurs
            .AnyAsync(u => u.Id == utilisateurId))
            return Forbid();

        // Affecter automatiquement l'auteur
        commentaire.IdUtilisateur = utilisateurId;
        commentaire.DateCreation = DateTime.Now;

        ModelState.Remove("IdUtilisateur");
        ModelState.Remove("DateCreation");

        // Vérifier les permissions sur la tâche
        if (!await _accessService.WorkItemsAutorises(User)
            .AnyAsync(w => w.Id == commentaire.WorkItemId))
        {
            ModelState.AddModelError("WorkItemId",
                "Vous ne pouvez pas accéder à cette tâche.");
        }

        if (ModelState.IsValid)
        {
            _context.Commentaires.Add(commentaire);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ChargerTaches(commentaire.WorkItemId);

        return View(commentaire);
    }

    // Formulaire de modification
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var commentaire = await AvecRelations()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (commentaire == null)
            return NotFound();

        if (!PeutModifier(commentaire))
            return Forbid();

        return View(commentaire);
    }

    // Modifier un commentaire
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int? id,
        [Bind("Id,Contenu")] Commentaire commentaire)
    {
        if (id != commentaire.Id)
            return NotFound();

        var ancienCommentaire = await AvecRelations()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (ancienCommentaire == null)
            return NotFound();

        if (!PeutModifier(ancienCommentaire))
            return Forbid();

        ModelState.Remove("IdUtilisateur");
        ModelState.Remove("DateCreation");
        ModelState.Remove("WorkItemId");

        if (ModelState.IsValid)
        {
            ancienCommentaire.Contenu = commentaire.Contenu;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        ancienCommentaire.Contenu = commentaire.Contenu;

        return View(ancienCommentaire);
    }

    // Confirmation de suppression
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var commentaire = await AvecRelations()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (commentaire == null)
            return NotFound();

        if (!PeutModifier(commentaire))
            return Forbid();

        return View(commentaire);
    }

    // Supprimer un commentaire
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        if (id == null)
            return NotFound();

        var commentaire = await AvecRelations()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (commentaire == null)
            return NotFound();

        if (!PeutModifier(commentaire))
            return Forbid();

        try
        {
            _context.Commentaires.Remove(commentaire);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("",
                "Impossible de supprimer ce commentaire.");

            return View("Delete", commentaire);
        }
    }

    // Charger uniquement les tâches autorisées
    private void ChargerTaches(int? workItemId = null)
    {
        ViewData["WorkItemId"] = new SelectList(
            _accessService.WorkItemsAutorises(User)
                .OrderBy(w => w.Titre),
            "Id",
            "Titre",
            workItemId);
    }

    // Vérifier les permissions de modification
    private bool PeutModifier(Commentaire commentaire)
    {
        if (User.IsInRole("Admin"))
            return true;

        var idUtilisateur = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(idUtilisateur, out int id)
            && commentaire.IdUtilisateur == id;
    }
}