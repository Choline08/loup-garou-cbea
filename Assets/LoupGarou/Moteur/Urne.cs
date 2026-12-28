using System.Collections.Generic;
using System.Linq;

namespace LoupGarou.Moteur
{
    /// <summary>
    /// Bulletins secrets, communs au vote d'élimination et à l'élection du maire.
    /// Un joueur peut changer d'avis : seul son dernier bulletin compte.
    /// </summary>
    public abstract class Urne
    {
        protected readonly Partie partie;

        /// <summary>Le choix de chaque votant ; null = il s'abstient.</summary>
        readonly Dictionary<Joueur, Joueur> choix = new Dictionary<Joueur, Joueur>();

        protected Urne(Partie partie) { this.partie = partie; }

        /// <summary>Joueurs qui ont le droit de voter.</summary>
        public IReadOnlyList<Joueur> Votants => partie.JoueursEnJeu.Where(j => j.PeutVoter).ToList();

        /// <summary>Joueurs pour qui on peut voter à ce tour.</summary>
        public abstract IReadOnlyList<Joueur> Candidats { get; }

        /// <summary>Faux si le vote d'un joueur pour lui-même est interdit.</summary>
        public abstract bool VotePourSoiPermis { get; }

        public IReadOnlyList<Joueur> CandidatsPour(Joueur votant) =>
            Candidats.Where(c => VotePourSoiPermis || c != votant).ToList();

        /// <summary>
        /// Un bulletin ne compte plus si le MJ a corrigé la partie entre-temps et que le votant
        /// ou le joueur choisi n'est plus en jeu.
        /// </summary>
        bool Compte(KeyValuePair<Joueur, Joueur> b) =>
            b.Key.EstEnJeu && b.Key.PeutVoter && (b.Value == null || Candidats.Contains(b.Value));

        /// <summary>Qui a voté pour qui, sans les abstentions.</summary>
        public IReadOnlyDictionary<Joueur, Joueur> Bulletins =>
            choix.Where(b => b.Value != null && Compte(b)).ToDictionary(b => b.Key, b => b.Value);

        public IReadOnlyList<Joueur> Abstentions =>
            choix.Where(b => b.Value == null && Compte(b)).Select(b => b.Key).OrderBy(j => j.Place).ToList();

        /// <summary>Le joueur a déposé un bulletin ou s'est abstenu.</summary>
        public bool AVote(Joueur votant) => choix.TryGetValue(votant, out var cible)
                                            && Compte(new KeyValuePair<Joueur, Joueur>(votant, cible));

        /// <summary>Votants dont on attend encore le bulletin.</summary>
        public IReadOnlyList<Joueur> EnAttente => Votants.Where(j => !AVote(j)).ToList();

        public void Voter(Joueur votant, Joueur cible)
        {
            ExigerVotant(votant);
            if (!Candidats.Contains(cible)) throw new RegleException($"On ne peut pas voter pour {cible} à ce tour.");
            if (cible == votant && !VotePourSoiPermis) throw new RegleException($"{votant} ne peut pas voter contre son propre nom.");
            choix[votant] = cible;
        }

        public bool AbstentionPermise => partie.Options.AbstentionPermise;

        public void Abstenir(Joueur votant)
        {
            ExigerVotant(votant);
            if (!AbstentionPermise) throw new RegleException("L'abstention n'est pas permise dans cette partie.");
            choix[votant] = null;
        }

        /// <summary>Le MJ annule un bulletin : le joueur peut voter de nouveau.</summary>
        public void Retirer(Joueur votant) => choix.Remove(votant);

        protected void Vider() => choix.Clear();

        protected System.Action CopierBulletins()
        {
            var copie = new Dictionary<Joueur, Joueur>(choix);
            return () =>
            {
                choix.Clear();
                foreach (var b in copie) choix[b.Key] = b.Value;
            };
        }

        static void ExigerVotant(Joueur votant)
        {
            if (!votant.EstEnJeu || !votant.PeutVoter) throw new RegleException($"{votant} ne peut pas voter.");
        }

        /// <summary>Nombre de voix de chaque joueur qui en a au moins une.</summary>
        public virtual Dictionary<Joueur, int> CompterLesVoix() =>
            Bulletins.Values.GroupBy(j => j).ToDictionary(g => g.Key, g => g.Count());

        /// <summary>Joueurs à égalité en tête (un seul s'il n'y a pas d'égalité, aucun sans voix).</summary>
        public IReadOnlyList<Joueur> EnTete()
        {
            var voix = CompterLesVoix();
            if (voix.Count == 0) return new List<Joueur>();
            int max = voix.Values.Max();
            return voix.Where(kv => kv.Value == max).Select(kv => kv.Key).OrderBy(j => j.Place).ToList();
        }
    }
}
