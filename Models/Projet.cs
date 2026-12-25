using System.ComponentModel.DataAnnotations;

namespace GestionProjet.Models;

public class Projet
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Nom { get; set; } = "";

    public string Description { get; set; } = "";

    public DateTime DateDebut { get; set; } = DateTime.Today;

    public DateTime DateFin { get; set; } = DateTime.Today.AddMonths(1);

    [Required]
    [StringLength(30)]
    public string Statut { get; set; } = "Planifie";

    public ICollection<MembreProjet> Membres { get; set; }
        = new List<MembreProjet>();

    public ICollection<Epic> Epics { get; set; }
        = new List<Epic>();
}