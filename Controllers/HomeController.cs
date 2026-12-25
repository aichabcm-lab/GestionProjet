using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GestionProjet.Data;
using GestionProjet.Models;
using GestionProjet.Services;

[Authorize(Roles = "Admin,ProductOwner,ScrumMaster,Developpeur")]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    private readonly ProjetAccessService _accessService;

    public HomeController(
        ApplicationDbContext context,
        ProjetAccessService accessService)
    {
        _context = context;
        _accessService = accessService;
    }

    public async Task<IActionResult> Index()
    {
        // Récupération du rôle connecté

        bool estAdmin = User.IsInRole("Admin");

        bool estProductOwner = User.IsInRole("ProductOwner");

        bool estScrumMaster = User.IsInRole("ScrumMaster");

        bool estDeveloppeur = User.IsInRole("Developpeur");


        // Récupération des projets autorisés

        var projets = _accessService.ProjetsAutorises(User);

        var membres = _accessService.MembresAutorises(User);

        var epics = _accessService.EpicsAutorises(User);

        var features = _accessService.FeaturesAutorisees(User);

        var userStories = _accessService.UserStoriesAutorisees(User);

        var workItems = _accessService.WorkItemsAutorises(User);

        var sprints = _accessService.SprintsAutorises(User);

        var commentaires = _accessService.CommentairesAutorises(User);


        // Informations du tableau de bord

        var dashboard = new DashboardViewModel
        {
            TotalUtilisateurs = estAdmin
                ? await _context.Utilisateurs.CountAsync()
                : 0,

            TotalProjets = await projets.CountAsync(),

            TotalMembres = estAdmin || estScrumMaster
                ? await membres.CountAsync()
                : 0,

            TotalEpics = estAdmin || estProductOwner
                ? await epics.CountAsync()
                : 0,

            TotalFeatures = estAdmin || estProductOwner
                ? await features.CountAsync()
                : 0,

            TotalUserStories = estAdmin || estProductOwner
                ? await userStories.CountAsync()
                : 0,

            TotalWorkItems = estAdmin || estScrumMaster || estDeveloppeur
                ? await workItems.CountAsync()
                : 0,

            TotalSprints = estAdmin || estScrumMaster
                ? await sprints.CountAsync()
                : 0,

            TotalCommentaires = await commentaires.CountAsync(),

            ProjetsEnCours = await projets
                .CountAsync(p => p.Statut == "EnCours"),

            ProjetsTermines = await projets
                .CountAsync(p => p.Statut == "Termine")
        };


        // Personnalisation selon le rôle

        if (estAdmin)
        {
            ViewBag.Role = "Administrateur";

            ViewBag.ImageRole = "admin.png";

            ViewBag.Message =
                "Organisez vos projets et accompagnez vos équipes vers la réussite.";

            ViewBag.PagePrincipale = "Projets";
        }
        else if (estProductOwner)
        {
            ViewBag.Role = "Product Owner";

            ViewBag.ImageRole = "product-owner.png";

            ViewBag.Message =
                "Transformez les besoins en fonctionnalités et donnez vie à vos idées.";

            ViewBag.PagePrincipale = "Projets";
        }
        else if (estScrumMaster)
        {
            ViewBag.Role = "Scrum Master";

            ViewBag.ImageRole = "scrum-master.jpeg";

            ViewBag.Message =
                "Accompagnez votre équipe, organisez vos sprints et favorisez la collaboration.";

            ViewBag.PagePrincipale = "Sprints";
        }
        else if (estDeveloppeur)
        {
            ViewBag.Role = "Développeur";

            ViewBag.ImageRole = "developpeur.png";

            ViewBag.Message =
                "Développez, innovez et transformez chaque tâche en réussite.";

            ViewBag.PagePrincipale = "WorkItems";
        }

        return View(dashboard);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    public IActionResult Error()
    {
        return View();
    }
}