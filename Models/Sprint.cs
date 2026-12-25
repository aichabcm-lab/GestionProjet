using System.ComponentModel.DataAnnotations;

namespace GestionProjet.Models;

public class Sprint
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Nom { get; set; } = "";

    public string? Objectif { get; set; }

    [DataType(DataType.Date)]
    public DateTime DateDebut { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    public DateTime DateFin { get; set; } = DateTime.Today.AddDays(14);

    [Required]
    [StringLength(30)]
    public string Statut { get; set; } = "Planifie";

    public int ProjetId { get; set; }

    public Projet? Projet { get; set; }

    public ICollection<WorkItem> WorkItems { get; set; }
        = new List<WorkItem>();
}