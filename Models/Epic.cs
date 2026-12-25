using System.ComponentModel.DataAnnotations;

namespace GestionProjet.Models;

public class Epic
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Titre { get; set; } = "";

    public string? Description { get; set; }

    [Required]
    [StringLength(30)]
    public string Statut { get; set; } = "Planifie";

    public int ProjetId { get; set; }

    public Projet? Projet { get; set; }

    public ICollection<Feature> Features { get; set; }
        = new List<Feature>();
}