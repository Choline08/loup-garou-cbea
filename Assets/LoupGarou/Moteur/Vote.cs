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
    public sealed class Vote : Urne
    {
        internal Vote(Partie partie) : base(partie) { }

        public override IReadOnlyList<Joueur> Candidats => partie.JoueursEnJeu.ToList();

        /// <summary>Sinon l'Ange pourrait voter contre lui-même sans que personne ne le voie.</summary>
        public override bool VotePourSoiPermis => false;

        /// <summary>Les bulletins, plus les 2 voix du Corbeau contre le joueur qu'il a désigné.</summary>
        public override Dictionary<Joueur, int> CompterLesVoix()
        {
            var voix = base.CompterLesVoix();
            var corbeau = partie.MarqueCorbeau;
            if (corbeau != null && corbeau.EstEnJeu)
                voix[corbeau] = (voix.TryGetValue(corbeau, out var n) ? n : 0) + 2;
            return voix;
        }

        public ResultatVote Decompter() => new ResultatVote(EnTete(), CompterLesVoix());

        /// <summary>
        /// Le MJ valide le résultat. En cas d'égalité : selon l'option de la partie,
        /// personne n'est éliminé, ou le maire tranche (choixDuMaire parmi les ex aequo).
        /// Renvoie le joueur visé, ou null si personne n'est éliminé.
        /// </summary>
        public Joueur Valider(Joueur choixDuMaire = null)
        {
            var r = Decompter();
            if (r.EnTete.Count == 0)
            {
                if (Abstentions.Count == 0) throw new RegleException("Personne n'a voté.");
                partie.VoteSansElimination("Tout le monde s'est abstenu");
                return null;
            }

            Joueur vise;
            if (!r.Egalite) vise = r.EnTete[0];
            else if (partie.Options.ModeEgalite == ModeEgalite.PersonneElimine) vise = null;
            else
            {
                if (choixDuMaire == null) throw new RegleException("Égalité : le Capitaine doit trancher.");
                if (!r.EnTete.Contains(choixDuMaire))
                    throw new RegleException("Le Capitaine doit choisir parmi les joueurs à égalité.");
                vise = choixDuMaire;
            }

            if (vise == null) partie.VoteSansElimination();
            else partie.EliminerParVote(vise);
            return vise;
        }
    }
}
