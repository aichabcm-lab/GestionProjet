using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using GestionProjet.Data;
using GestionProjet.Models;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _context;

    private readonly PasswordHasher<Utilisateur> _passwordHasher
        = new PasswordHasher<Utilisateur>();

    public AccountController(ApplicationDbContext context)
    {
        _context = context;
    }


    // AFFICHER LA PAGE DE CONNEXION

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectionParRole(
                User.FindFirstValue(ClaimTypes.Role));
        }

        return View();
    }


    // VÉRIFIER LES INFORMATIONS DE CONNEXION

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var utilisateur = await _context.Utilisateurs
            .FirstOrDefaultAsync(u => u.Email == model.Email);

        if (utilisateur == null)
        {
            ModelState.AddModelError("",
                "Email ou mot de passe incorrect.");

            return View(model);
        }


        // VÉRIFICATION DU MOT DE PASSE

        PasswordVerificationResult resultat;

        try
        {
            resultat = _passwordHasher.VerifyHashedPassword(
                utilisateur,
                utilisateur.MotDePasse,
                model.MotDePasse);
        }
        catch (FormatException)
        {
            resultat = PasswordVerificationResult.Failed;
        }

        if (resultat == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("",
                "Email ou mot de passe incorrect.");

            return View(model);
        }


        // VÉRIFICATION DU RÔLE

        if (utilisateur.Role != "Admin" &&
            utilisateur.Role != "ProductOwner" &&
            utilisateur.Role != "ScrumMaster" &&
            utilisateur.Role != "Developpeur")
        {
            ModelState.AddModelError("", "Rôle invalide.");

            return View(model);
        }


        // INFORMATIONS DE L'UTILISATEUR CONNECTÉ

        var claims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                utilisateur.Id.ToString()),

            new Claim(
                ClaimTypes.Name,
                utilisateur.Nom + " " + utilisateur.Prenom),

            new Claim(
                ClaimTypes.Email,
                utilisateur.Email),

            new Claim(
                ClaimTypes.Role,
                utilisateur.Role)
        };


        // CRÉATION DE L'IDENTITÉ

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);


        // CRÉATION DE LA SESSION

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));


        // REDIRECTION VERS LE TABLEAU DE BORD

        return RedirectionParRole(utilisateur.Role);
    }


    // REDIRECTION DYNAMIQUE

    private IActionResult RedirectionParRole(string? role)
    {
        return role switch
        {
            "Admin" =>
                RedirectToAction("Index", "Home"),

            "ProductOwner" =>
                RedirectToAction("Index", "Home"),

            "ScrumMaster" =>
                RedirectToAction("Index", "Home"),

            "Developpeur" =>
                RedirectToAction("Index", "Home"),

            _ =>
                RedirectToAction("AccessDenied", "Account")
        };
    }


    // DÉCONNEXION

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return RedirectToAction("Login");
    }


    // ACCÈS REFUSÉ

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }
}