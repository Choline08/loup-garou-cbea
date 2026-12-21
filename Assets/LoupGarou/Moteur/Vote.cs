using System.Collections.Generic;
using System.Linq;

namespace LoupGarou.Moteur
{
    public sealed class ResultatVote
    {
        /// <summary>Joueurs à égalité en tête (un seul s'il n'y a pas d'égalité).</summary>
        public IReadOnlyList<Joueur> EnTete { get; }
        public IReadOnlyDictionary<Joueur, int> Voix { get; }
        public bool Egalite => EnTete.Count > 1;

        public ResultatVote(IReadOnlyList<Joueur> enTete, IReadOnlyDictionary<Joueur, int> voix)
        {
            EnTete = enTete;
            Voix = voix;
        }
    }

    /// <summary>
    /// Vote secret dans l'application. En vote physique, le MJ saisit directement
    /// l'éliminé avec <see cref="Partie.EliminerParVote"/>.
    /// </summary>
    public sealed class Vote
    {
        readonly Partie partie;
        readonly Dictionary<Joueur, Joueur> bulletins = new Dictionary<Joueur, Joueur>();

        internal Vote(Partie partie) { this.partie = partie; }

        public IReadOnlyDictionary<Joueur, Joueur> Bulletins => bulletins;

        public void Voter(Joueur votant, Joueur cible)
        {
            if (!votant.EstEnJeu || !votant.PeutVoter) throw new RegleException($"{votant} ne peut pas voter.");
            if (!cible.EstEnJeu) throw new RegleException($"{cible} n'est plus en jeu.");
            bulletins[votant] = cible;
        }

        /// <summary>Décompte, avec les 2 voix du Corbeau contre le joueur qu'il a désigné.</summary>
        public ResultatVote Decompter()
        {
            var voix = new Dictionary<Joueur, int>();
            foreach (var cible in bulletins.Values)
                voix[cible] = voix.TryGetValue(cible, out var n) ? n + 1 : 1;

            var corbeau = partie.MarqueCorbeau;
            if (corbeau != null && corbeau.EstEnJeu)
                voix[corbeau] = (voix.TryGetValue(corbeau, out var n) ? n : 0) + 2;

            if (voix.Count == 0) return new ResultatVote(new List<Joueur>(), voix);
            int max = voix.Values.Max();
            var enTete = voix.Where(kv => kv.Value == max).Select(kv => kv.Key).OrderBy(j => j.Place).ToList();
            return new ResultatVote(enTete, voix);
        }

        /// <summary>
        /// Le MJ valide le résultat. En cas d'égalité : selon l'option de la partie,
        /// personne n'est éliminé, ou le maire tranche (choixDuMaire parmi les ex aequo).
        /// Renvoie le joueur visé, ou null si personne n'est éliminé.
        /// </summary>
        public Joueur Valider(Joueur choixDuMaire = null)
        {
            var r = Decompter();
            if (r.EnTete.Count == 0) throw new RegleException("Personne n'a voté.");

            Joueur vise;
            if (!r.Egalite) vise = r.EnTete[0];
            else if (partie.Options.ModeEgalite == ModeEgalite.PersonneElimine) vise = null;
            else
            {
                if (choixDuMaire == null) throw new RegleException("Égalité : le maire doit trancher.");
                if (!r.EnTete.Contains(choixDuMaire))
                    throw new RegleException("Le maire doit choisir parmi les joueurs à égalité.");
                vise = choixDuMaire;
            }

            if (vise == null) partie.VoteSansElimination();
            else partie.EliminerParVote(vise);
            return vise;
        }
    }
}
