using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LoupGarou.Moteur;

namespace LoupGarou.MJ
{
    /// <summary>Tout ce qui peut faire avancer une partie. Sauvegardé par son nom : ne pas renommer.</summary>
    public enum TypeGeste
    {
        TerminerDistribution, Annuler, FaireChoisir, ChoixDeCarte, ValiderChoixRecu, ValiderEtape, PasserEtape,
        CalculerAube, ConfirmerAube, SaisirDecision, AnnoncerVote, OuvrirUrne, CloreUrne, RecevoirBulletin, SaisirBulletin,
        RetirerBulletin, ElireMaire, ValiderElection, EliminerParVote, PersonneElimine, ValiderVote, SecondVote,
        PasserALaNuit, RetirerCarte, RendreCarte, ContinuerMalgreLaVictoire, RevelerLaFin,
    }

    /// <summary>
    /// La distribution de départ, puis chaque geste dans l'ordre. En les refaisant un par un, on retrouve exactement la
    /// même partie, historique du bouton « Annuler » compris.
    /// </summary>
    public sealed class EnregistrementPartie
    {
        public Variante Variante { get; }
        public OptionsPartie Options { get; }
        public IReadOnlyList<AttributionJoueur> Joueurs { get; }
        public IReadOnlyList<DefinitionCarte> HorsJeu { get; }
        public IReadOnlyList<DefinitionCarte> Ecartees { get; }

        /// <summary>Pour que le tirage au sort du Capitaine donne deux fois le même résultat.</summary>
        public int Graine { get; }

        /// <summary>Une ligne par geste : son nom, puis ses valeurs, séparés par « | ».</summary>
        public IReadOnlyList<string> Gestes => gestes;
        internal readonly List<string> gestes = new List<string>();

        internal EnregistrementPartie(Partie partie, int graine)
            : this(partie.Variante, partie.Options,
                partie.Joueurs.Select(j => new AttributionJoueur(j.Pseudo, j.Cartes.Select(c => c.Definition).ToArray())),
                partie.CartesHorsJeu, partie.CartesEcartees, graine, new string[0]) { }

        public EnregistrementPartie(Variante variante, OptionsPartie options, IEnumerable<AttributionJoueur> joueurs,
            IEnumerable<DefinitionCarte> horsJeu, IEnumerable<DefinitionCarte> ecartees, int graine, IEnumerable<string> gestes)
        {
            Variante = variante;
            Options = options;
            Joueurs = joueurs.ToList();
            HorsJeu = horsJeu.ToList();
            Ecartees = ecartees.ToList();
            Graine = graine;
            this.gestes.AddRange(gestes);
        }

        /// <summary>Refait toute la partie. Lève une erreur si l'enregistrement est abîmé.</summary>
        public PiloteMJ Rejouer()
        {
            var pilote = new PiloteMJ(new Partie(Variante, Options, Joueurs, HorsJeu, Ecartees), Graine);
            foreach (var geste in gestes) pilote.Refaire(geste);
            return pilote;
        }
    }

    public sealed partial class PiloteMJ
    {
        int gesteEnCours;

        /// <summary>
        /// À appeler au début de toute méthode publique qui change la partie. Un geste qui en appelle un autre n'est noté
        /// qu'une fois. Tests/RepriseTests.cs vérifie que rien n'est oublié.
        /// </summary>
        FinDuGeste Geste(TypeGeste type, params object[] valeurs)
        {
            if (gesteEnCours++ == 0)
                Enregistrement.gestes.Add(string.Join("|", new object[] { type }.Concat(valeurs)
                    .Select(v => Convert.ToString(v, CultureInfo.InvariantCulture))));
            return new FinDuGeste(this);
        }

        readonly struct FinDuGeste : IDisposable
        {
            readonly PiloteMJ pilote;
            public FinDuGeste(PiloteMJ pilote) { this.pilote = pilote; }
            public void Dispose() => pilote.gesteEnCours--;
        }

        internal void Refaire(string geste)
        {
            var v = geste.Split('|');
            int? Nombre(int i) => v[i].Length == 0 ? (int?)null : int.Parse(v[i], CultureInfo.InvariantCulture);
            Joueur J(int i) => Nombre(i) is int id ? Partie.Joueurs[id] : null;
            DefinitionCarte Carte(int i) => v[i].Length == 0 ? null : CatalogueCartes.ParId(v[i]);
            bool Oui(int i) => bool.Parse(v[i]);

            switch ((TypeGeste)Enum.Parse(typeof(TypeGeste), v[0]))
            {
                case TypeGeste.TerminerDistribution: TerminerDistribution(); break;
                case TypeGeste.Annuler: Annuler(); break;
                case TypeGeste.FaireChoisir: FaireChoisirSurTelephone(); break;
                case TypeGeste.ChoixDeCarte: RecevoirChoixDeCarte(J(1), Carte(2)); break;
                case TypeGeste.ValiderChoixRecu: ValiderChoixRecu(); break;
                case TypeGeste.ValiderEtape:
                    ValiderEtape(new ChoixEtape
                    {
                        Joueur1 = J(1), Joueur2 = J(2), Carte = Carte(3), Sauver = Oui(4), Victime = J(5),
                        DevenirLoup = Oui(6), Infecter = Oui(7),
                    });
                    break;
                case TypeGeste.PasserEtape: PasserEtape(); break;
                case TypeGeste.CalculerAube: CalculerAube(); break;
                case TypeGeste.ConfirmerAube: ConfirmerAube(Enumerable.Range(1, v.Length - 1).Select(J).ToList()); break;
                case TypeGeste.SaisirDecision: SaisirDecision(J(1)); break;
                case TypeGeste.AnnoncerVote: VoteAnnonce = Oui(1); break;
                case TypeGeste.OuvrirUrne: OuvrirUrne(); break;
                case TypeGeste.CloreUrne: CloreUrne(); break;
                case TypeGeste.RecevoirBulletin: RecevoirBulletin(J(1), Nombre(2).Value, J(3)); break;
                case TypeGeste.SaisirBulletin: SaisirBulletin(J(1), J(2)); break;
                case TypeGeste.RetirerBulletin: RetirerBulletin(J(1)); break;
                case TypeGeste.ElireMaire: ElireMaire(J(1)); break;
                case TypeGeste.ValiderElection: ValiderElection(); break;
                case TypeGeste.EliminerParVote: EliminerParVote(J(1)); break;
                case TypeGeste.PersonneElimine: PersonneElimine(); break;
                case TypeGeste.ValiderVote: ValiderVote(J(1)); break;
                case TypeGeste.SecondVote: JugeBegueDemandeUnSecondVote(); break;
                case TypeGeste.PasserALaNuit: PasserALaNuit(); break;
                case TypeGeste.RetirerCarte: RetirerCarte(J(1)); break;
                case TypeGeste.RendreCarte: RendreCarte(J(1)); break;
                case TypeGeste.ContinuerMalgreLaVictoire: ContinuerMalgreLaVictoire(); break;
                case TypeGeste.RevelerLaFin: RevelerLaFin(); break;
            }
        }
    }
}
