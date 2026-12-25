using System.ComponentModel.DataAnnotations;

namespace GestionProjet.Models;

public class Feature
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Titre { get; set; } = "";

    public string? Description { get; set; }

    [Required]
    [StringLength(30)]
    public string Statut { get; set; } = "Planifie";

    public int EpicId { get; set; }

    public Epic? Epic { get; set; }

    public ICollection<UserStory> UserStories { get; set; }
        = new List<UserStory>();
}