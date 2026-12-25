using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using GestionProjet.Models;
using GestionProjet.Data;

[Authorize(Roles = "Admin")]
public class UtilisateursController : Controller
{
    private readonly ApplicationDbContext _context;

    private readonly PasswordHasher<Utilisateur> _passwordHasher
        = new PasswordHasher<Utilisateur>();

    public UtilisateursController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Afficher la liste des utilisateurs
    public async Task<IActionResult> Index()
    {
        return View(await _context.Utilisateurs.ToListAsync());
    }

    // Afficher les détails
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var utilisateur = await _context.Utilisateurs
            .FirstOrDefaultAsync(m => m.Id == id);

        if (utilisateur == null)
        {
            return NotFound();
        }

        return View(utilisateur);
    }

    // Formulaire de création
    public IActionResult Create()
    {
        return View(new Utilisateur());
    }

    // Ajouter un utilisateur
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Nom,Prenom,Email,MotDePasse,Role")] Utilisateur utilisateur)
    {
        if (await _context.Utilisateurs
            .AnyAsync(u => u.Email == utilisateur.Email))
        {
            ModelState.AddModelError("Email",
                "Cette adresse email existe déjà.");
        }

        if (!RoleValide(utilisateur.Role))
        {
            ModelState.AddModelError("Role", "Rôle invalide.");
        }

        if (string.IsNullOrWhiteSpace(utilisateur.MotDePasse)
            || utilisateur.MotDePasse.Length < 8)
        {
            ModelState.AddModelError("MotDePasse",
                "Le mot de passe doit contenir au moins 8 caractères.");
        }

        if (ModelState.IsValid)
        {
            utilisateur.DateInscription = DateTime.Now;

            utilisateur.MotDePasse = _passwordHasher.HashPassword(
                utilisateur, utilisateur.MotDePasse);

            _context.Add(utilisateur);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        return View(utilisateur);
    }

    // Formulaire de modification
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var utilisateur = await _context.Utilisateurs
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);

        if (utilisateur == null)
        {
            return NotFound();
        }

        utilisateur.MotDePasse = "";

        return View(utilisateur);
    }

    // Modifier un utilisateur
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int? id,
        [Bind("Id,Nom,Prenom,Email,Role")] Utilisateur utilisateur)
    {
        if (id != utilisateur.Id)
        {
            return NotFound();
        }

        var ancienUtilisateur = await _context.Utilisateurs
            .FindAsync(id);

        if (ancienUtilisateur == null)
        {
            return NotFound();
        }

        ModelState.Remove("MotDePasse");

        if (await _context.Utilisateurs.AnyAsync(u =>
            u.Email == utilisateur.Email &&
            u.Id != utilisateur.Id))
        {
            ModelState.AddModelError("Email",
                "Cette adresse email existe déjà.");
        }

        if (!RoleValide(utilisateur.Role))
        {
            ModelState.AddModelError("Role", "Rôle invalide.");
        }

        // Protéger le rôle du dernier administrateur
        if (ancienUtilisateur.Role == "Admin" &&
            utilisateur.Role != "Admin")
        {
            var nombreAdmins = await _context.Utilisateurs
                .CountAsync(u => u.Role == "Admin");

            if (nombreAdmins <= 1)
            {
                ModelState.AddModelError("Role",
                    "Impossible de modifier le rôle du dernier administrateur.");
            }
        }

        if (ModelState.IsValid)
        {
            ancienUtilisateur.Nom = utilisateur.Nom;
            ancienUtilisateur.Prenom = utilisateur.Prenom;
            ancienUtilisateur.Email = utilisateur.Email;
            ancienUtilisateur.Role = utilisateur.Role;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        return View(utilisateur);
    }

    // Confirmation de suppression
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var utilisateur = await _context.Utilisateurs
            .FirstOrDefaultAsync(m => m.Id == id);

        if (utilisateur == null)
        {
            return NotFound();
        }

        return View(utilisateur);
    }

    // Supprimer un utilisateur
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var utilisateur = await _context.Utilisateurs.FindAsync(id);

        if (utilisateur == null)
        {
            return NotFound();
        }

        // Empêcher la suppression du dernier administrateur
        if (utilisateur.Role == "Admin")
        {
            var nombreAdmins = await _context.Utilisateurs
                .CountAsync(u => u.Role == "Admin");

            if (nombreAdmins <= 1)
            {
                ModelState.AddModelError("",
                    "Impossible de supprimer le dernier administrateur.");

                return View("Delete", utilisateur);
            }
        }

        _context.Utilisateurs.Remove(utilisateur);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("",
                "Impossible de supprimer cet utilisateur.");

            return View("Delete", utilisateur);
        }

        return RedirectToAction(nameof(Index));
    }

    // Vérifier le rôle
    private bool RoleValide(string role)
    {
        return role == "Admin"
            || role == "ProductOwner"
            || role == "ScrumMaster"
            || role == "Developpeur";
    }
}