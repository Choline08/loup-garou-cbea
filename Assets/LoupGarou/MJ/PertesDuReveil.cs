using System.Collections.Generic;
using System.Linq;
using LoupGarou.Moteur;

namespace LoupGarou.MJ
{
    /// <summary>
    /// Les pertes que le MJ vérifie et corrige avant de réveiller le village. Il touche un joueur ; son
    /// amoureux est sélectionné avec lui. Seules les attaques sont données au moteur : c'est lui qui
    /// applique la perte de l'amoureux, qui n'est donc comptée qu'une fois.
    /// </summary>
    public sealed class PertesDuReveil
    {
        readonly Partie partie;
        readonly List<Joueur> attaques;

        public PertesDuReveil(Partie partie, IEnumerable<Joueur> attaques)
        {
            this.partie = partie;
            this.attaques = attaques.ToList();
        }

        /// <summary>À passer à PiloteMJ.ConfirmerAube : un joueur attaqué deux fois y figure deux fois.</summary>
        public IReadOnlyList<Joueur> Attaques => attaques;

        /// <summary>
        /// Nombre de cartes que ce joueur perdra au réveil, amoureux compris. Recalculé à chaque fois : le MJ
        /// peut entre-temps retirer ou rendre une carte dans l'onglet Joueurs.
        /// </summary>
        public int Perdues(Joueur j) => partie.CartesPerduesParAttaques(attaques).TryGetValue(j, out int n) ? n : 0;

        /// <summary>Le joueur ne perd une carte que parce que son amoureux est attaqué.</summary>
        public bool ParAmour(Joueur j) => Perdues(j) > 0 && !attaques.Contains(j);

        /// <summary>
        /// Une carte de plus ; quand il les perd déjà toutes, plus aucune. Les amoureux perdent toujours
        /// ensemble : ils sont aussi libérés ensemble.
        /// </summary>
        public void Toucher(Joueur j)
        {
            if (Perdues(j) < j.CartesRestantes) attaques.Add(j);
            else attaques.RemoveAll(x => x == j || x == partie.AmoureuxDe(j));
        }
    }
}
