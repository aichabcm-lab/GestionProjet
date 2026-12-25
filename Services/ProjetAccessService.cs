using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using GestionProjet.Data;
using GestionProjet.Models;

namespace GestionProjet.Services
{
    public class ProjetAccessService
    {
        private readonly ApplicationDbContext _context;

        public ProjetAccessService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Identifiant de l'utilisateur connecté
        public int UtilisateurId(ClaimsPrincipal user)
        {
            return int.TryParse(
                user.FindFirstValue(ClaimTypes.NameIdentifier),
                out int id) ? id : 0;
        }

        // Liste des projets autorisés
        public IQueryable<Projet> ProjetsAutorises(
            ClaimsPrincipal user)
        {
            if (user.Identity?.IsAuthenticated != true)
            {
                return _context.Projets.Where(p => false);
            }

            if (user.IsInRole("Admin"))
            {
                return _context.Projets;
            }

            int utilisateurId = UtilisateurId(user);

            if (utilisateurId <= 0)
            {
                return _context.Projets.Where(p => false);
            }

            return _context.Projets.Where(p =>
                p.Membres.Any(m =>
                    m.UtilisateurId == utilisateurId));
        }

        // Identifiants des projets autorisés
        public IQueryable<int> ProjetIds(
            ClaimsPrincipal user)
        {
            return ProjetsAutorises(user)
                .Select(p => p.Id);
        }

        // Vérifier l'accès à un projet
        public async Task<bool> PeutAccederAsync(
            ClaimsPrincipal user, int projetId)
        {
            return await ProjetsAutorises(user)
                .AnyAsync(p => p.Id == projetId);
        }

        // Epics autorisés
        public IQueryable<Epic> EpicsAutorises(
            ClaimsPrincipal user)
        {
            var ids = ProjetIds(user);

            return _context.Epics.Where(e =>
                ids.Contains(e.ProjetId));
        }

        // Features autorisées
        public IQueryable<Feature> FeaturesAutorisees(
            ClaimsPrincipal user)
        {
            var ids = EpicsAutorises(user)
                .Select(e => e.Id);

            return _context.Features.Where(f =>
                ids.Contains(f.EpicId));
        }

        // User Stories autorisées
        public IQueryable<UserStory> UserStoriesAutorisees(
            ClaimsPrincipal user)
        {
            var ids = FeaturesAutorisees(user)
                .Select(f => f.Id);

            return _context.UserStories.Where(u =>
                ids.Contains(u.FeatureId));
        }

        // Sprints autorisés
        public IQueryable<Sprint> SprintsAutorises(
            ClaimsPrincipal user)
        {
            var ids = ProjetIds(user);

            return _context.Sprints.Where(s =>
                ids.Contains(s.ProjetId));
        }

        // Work Items autorisés
        public IQueryable<WorkItem> WorkItemsAutorises(
            ClaimsPrincipal user)
        {
            var ids = UserStoriesAutorisees(user)
                .Select(u => u.Id);

            return _context.WorkItems.Where(w =>
                ids.Contains(w.UserStoryId));
        }

        // Commentaires autorisés
        public IQueryable<Commentaire> CommentairesAutorises(
            ClaimsPrincipal user)
        {
            var ids = WorkItemsAutorises(user)
                .Select(w => w.Id);

            return _context.Commentaires.Where(c =>
                ids.Contains(c.WorkItemId));
        }

        // Membres autorisés
        public IQueryable<MembreProjet> MembresAutorises(
            ClaimsPrincipal user)
        {
            var ids = ProjetIds(user);

            return _context.MembresProjet.Where(m =>
                ids.Contains(m.ProjetId));
        }
    }
}