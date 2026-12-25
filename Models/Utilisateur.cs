using System.ComponentModel.DataAnnotations;

namespace GestionProjet.Models;

public class Utilisateur
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Nom { get; set; } = "";

    [Required]
    [StringLength(100)]
    public string Prenom { get; set; } = "";

    [Required]
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = "";

    [Required]
    public string MotDePasse { get; set; } = "";

    [Required]
    [StringLength(30)]
    public string Role { get; set; } = "";

    public DateTime DateInscription { get; set; } = DateTime.Now;

    public ICollection<MembreProjet> Projets { get; set; }
        = new List<MembreProjet>();
}