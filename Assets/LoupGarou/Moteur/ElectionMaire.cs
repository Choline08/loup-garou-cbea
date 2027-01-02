using System;
using System.Collections.Generic;
using System.Linq;

namespace LoupGarou.Moteur
{
    /// <summary>
    /// Élection du maire dans l'application, après la 1re nuit. En cas d'égalité, on revote
    /// entre les ex aequo ; si l'égalité persiste, le MJ tire au sort.
    /// En vote physique, le MJ saisit directement l'élu avec <see cref="Partie.ElireMaire"/>.
    /// </summary>
    public sealed class ElectionMaire : Urne
    {
        /// <summary>1 au premier tour, 2 au revote entre les ex aequo.</summary>
        public int Tour { get; private set; } = 1;

        /// <summary>Au revote : les ex aequo du premier tour. Null au premier tour.</summary>
        List<Joueur> exAequo;

        internal ElectionMaire(Partie partie) : base(partie) { }

        public override IReadOnlyList<Joueur> Candidats =>
            (exAequo ?? partie.Joueurs).Where(j => j.EstEnJeu && j.PeutEtreMaire).ToList();

        public override bool VotePourSoiPermis => true;

        /// <summary>
        /// Pour annuler la validation d'un tour. Les bulletins ne sont remis que si le tour a changé :
        /// sinon, ceux qui sont arrivés entre-temps restent dans l'urne.
        /// </summary>
        public Action Memoriser()
        {
            int tour = Tour;
            var candidats = exAequo;
            var bulletins = CopierBulletins();
            return () =>
            {
                if (Tour == tour) return;
                Tour = tour;
                exAequo = candidats;
                bulletins();
            };
        }

        /// <summary>
        /// Le MJ valide le tour. Renvoie le maire élu, ou null si un revote est nécessaire
        /// (les candidats deviennent alors les ex aequo).
        /// </summary>
        public Joueur Valider(Random hasard)
        {
            var tete = EnTete();
            if (tete.Count == 0) throw new RegleException("Aucun joueur n'a de voix : il faut voter pour élire le Capitaine.");
            Joueur elu;
            if (tete.Count == 1) elu = tete[0];
            else if (Tour == 1)
            {
                Tour = 2;
                exAequo = tete.ToList();
                Vider();
                partie.Noter("Égalité à l'élection du Capitaine : on revote entre " + string.Join(", ", tete) + ".");
                return null;
            }
            else
            {
                elu = tete[hasard.Next(tete.Count)];
                partie.Noter("Égalité persistante : le MJ tire au sort le Capitaine.");
            }
            partie.ElireMaire(elu);
            return elu;
        }
    }
}
