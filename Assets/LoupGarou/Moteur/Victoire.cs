using System.Linq;

namespace LoupGarou.Moteur
{
    public enum Victoire
    {
        /// <summary>La partie continue.</summary>
        EnCours,
        Village,
        Loups,
        /// <summary>Des amoureux de camps différents sont les seuls survivants.</summary>
        Amoureux,
        Ange,
        /// <summary>Tout le monde est éliminé.</summary>
        Personne,
    }

    public sealed partial class Partie
    {
        /// <summary>
        /// Vérifie si un camp a gagné. À appeler après chaque aube, chaque vote
        /// et chaque tir du Chasseur.
        /// </summary>
        public Victoire Vainqueur()
        {
            if (AngeAGagne) return Victoire.Ange;

            var enJeu = JoueursEnJeu.ToList();
            if (enJeu.Count == 0) return Victoire.Personne;

            // Amoureux de camps différents : tant qu'ils vivent, ni le village ni les loups ne gagnent.
            if (Amoureux1 != null && Amoureux1.EstEnJeu && Amoureux2.EstEnJeu
                && CampActuel(Amoureux1) != CampActuel(Amoureux2))
                return enJeu.Count == 2 ? Victoire.Amoureux : Victoire.EnCours;

            int loups = enJeu.Count(j => j.EstLoup);
            if (loups == 0) return Victoire.Village;
            if (loups == enJeu.Count) return Victoire.Loups;
            return Victoire.EnCours;
        }
    }
}
