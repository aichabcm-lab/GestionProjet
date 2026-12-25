using System.Collections.Generic;

namespace GestionProjet.Models
{
    public class StatistiquesViewModel
    {
        public Dictionary<int, string> NomsProjets { get; set; } = new();

        public Dictionary<int, int> MembresParProjet { get; set; } = new();

        public int TotalMembres { get; set; }

        public string? ProjetPlusRecent { get; set; }

        public List<string> TachesSansEcheance { get; set; } = new();

        public List<string> TachesEnRetard { get; set; } = new();

        public List<string> ProjetsSansMembres { get; set; } = new();

        public string? ProjetPlusDeMembres { get; set; }

        public bool ExisteBug { get; set; }

        public List<string> InitialesUtilisateurs { get; set; } = new();

        public Dictionary<int, int> ProjetsParAnnee { get; set; } = new();
    }
}