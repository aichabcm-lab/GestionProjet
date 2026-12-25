using System.ComponentModel.DataAnnotations;

namespace GestionProjet.Models;

public class UserStory
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Titre { get; set; } = "";

    public string? Description { get; set; }

    public string? CriteresAcceptation { get; set; }

    [Required]
    public int Priorite { get; set; } = 1;

    [Required]
    [StringLength(30)]
    public string Statut { get; set; } = "Planifie";

    public int FeatureId { get; set; }

    public Feature? Feature { get; set; }

    public ICollection<WorkItem> WorkItems { get; set; }
        = new List<WorkItem>();
}