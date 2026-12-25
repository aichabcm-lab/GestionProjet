using System.ComponentModel.DataAnnotations;

namespace GestionProjet.Models;

public class WorkItem
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Titre { get; set; } = "";

    public string? Description { get; set; }

    [Required]
    [StringLength(30)]
    public string Type { get; set; } = "Tache";

    [Required]
    [StringLength(30)]
    public string Statut { get; set; } = "Planifie";

    [DataType(DataType.Date)]
    public DateTime? DateEcheance { get; set; }

    public int UserStoryId { get; set; }

    public UserStory? UserStory { get; set; }

    public int SprintId { get; set; }

    public Sprint? Sprint { get; set; }

    public int? ProjetId { get; set; }

    public Projet? Projet { get; set; }

    public ICollection<Commentaire> Commentaires { get; set; }
        = new List<Commentaire>();
}