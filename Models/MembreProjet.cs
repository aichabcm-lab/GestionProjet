using System.ComponentModel.DataAnnotations;

namespace GestionProjet.Models;

public class MembreProjet
{
    public int Id { get; set; }

    public DateTime DateAjout { get; set; } = DateTime.Now;

    [Required]
    [StringLength(50)]
    public string RoleDansProjet { get; set; } = "";

    public int UtilisateurId { get; set; }
    public Utilisateur? Utilisateur { get; set; }

    public int ProjetId { get; set; }
    public Projet? Projet { get; set; }
}