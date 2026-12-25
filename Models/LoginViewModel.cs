using System.ComponentModel.DataAnnotations;

namespace GestionProjet.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Veuillez saisir votre email.")]
    [EmailAddress(ErrorMessage = "Email invalide.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Veuillez saisir votre mot de passe.")]
    [DataType(DataType.Password)]
    public string MotDePasse { get; set; } = "";
}