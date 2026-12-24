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
    public sealed class ElectionMaire
    {
        readonly Partie partie;
        readonly Dictionary<Joueur, Joueur> bulletins = new Dictionary<Joueur, Joueur>();

        /// <summary>1 au premier tour, 2 au revote entre les ex aequo.</summary>
        public int Tour { get; private set; } = 1;

        /// <summary>Joueurs pour qui on peut voter à ce tour.</summary>
        public IReadOnlyList<Joueur> Candidats { get; private set; }

        internal ElectionMaire(Partie partie)
        {
            this.partie = partie;
            Candidats = partie.JoueursEnJeu.Where(j => j.PeutEtreMaire).ToList();
        }

        public void Voter(Joueur votant, Joueur cible)
        {
            if (!votant.EstEnJeu || !votant.PeutVoter) throw new RegleException($"{votant} ne peut pas voter.");
            if (!Candidats.Contains(cible)) throw new RegleException($"{cible} n'est pas candidat à ce tour.");
            bulletins[votant] = cible;
        }

        public IReadOnlyList<Joueur> EnTete()
        {
            if (bulletins.Count == 0) return new List<Joueur>();
            var voix = bulletins.Values.GroupBy(j => j).ToDictionary(g => g.Key, g => g.Count());
            int max = voix.Values.Max();
            return voix.Where(kv => kv.Value == max).Select(kv => kv.Key).OrderBy(j => j.Place).ToList();
        }

        /// <summary>
        /// Le MJ valide le tour. Renvoie le maire élu, ou null si un revote est nécessaire
        /// (les candidats deviennent alors les ex aequo).
        /// </summary>
        public Joueur Valider(Random hasard)
        {
            var tete = EnTete();
            if (tete.Count == 0) throw new RegleException("Personne n'a voté.");
            Joueur elu;
            if (tete.Count == 1) elu = tete[0];
            else if (Tour == 1)
            {
                Tour = 2;
                Candidats = tete;
                bulletins.Clear();
                partie.Noter("Égalité à l'élection du maire : on revote entre " + string.Join(", ", tete) + ".");
                return null;
            }
            else
            {
                elu = tete[hasard.Next(tete.Count)];
                partie.Noter("Égalité persistante : le MJ tire au sort le maire.");
            }
            partie.ElireMaire(elu);
            return elu;
        }
    }
}
