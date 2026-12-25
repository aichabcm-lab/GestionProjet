namespace GestionProjet.Models
{
    public class DashboardViewModel
    {
        public int TotalUtilisateurs { get; set; }
        public int TotalProjets { get; set; }
        public int TotalMembres { get; set; }
        public int TotalEpics { get; set; }
        public int TotalFeatures { get; set; }
        public int TotalUserStories { get; set; }
        public int TotalWorkItems { get; set; }
        public int TotalSprints { get; set; }
        public int TotalCommentaires { get; set; }

        public int ProjetsEnCours { get; set; }
        public int ProjetsTermines { get; set; }
    }
}