using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionProjet.Models;

public class Commentaire
{
    public int Id { get; set; }

    [Required]
    public string Contenu { get; set; } = "";

    public DateTime DateCreation { get; set; } = DateTime.Now;

    public int IdUtilisateur { get; set; }

    [ForeignKey(nameof(IdUtilisateur))]
    public Utilisateur? Utilisateur { get; set; }

    public int WorkItemId { get; set; }

    public WorkItem? WorkItem { get; set; }
}