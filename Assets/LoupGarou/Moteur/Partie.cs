using System;
using System.Collections.Generic;
using System.Linq;

namespace LoupGarou.Moteur
{
    public enum ModeVote { Physique, DansApplication }

    public enum ModeEgalite { PersonneElimine, MaireTranche }

    public sealed class OptionsPartie
    {
        public ModeVote ModeVote { get; set; } = ModeVote.Physique;
        /// <summary>Demande de Coline : le Capitaine tranche toujours. L'autre règle reste dans le moteur, mais l'application ne la propose plus.</summary>
        public ModeEgalite ModeEgalite { get; set; } = ModeEgalite.MaireTranche;

        /// <summary>Vote dans l'application : les joueurs ont un bouton « Je m'abstiens ».</summary>
        public bool AbstentionPermise { get; set; } = true;

        /// <summary>Vote dans l'application : une fois le résultat validé, les joueurs voient le nombre de voix.</summary>
        public bool VoixVisibles { get; set; } = false;
    }

    /// <summary>Cartes données à un joueur avant le début de la partie.</summary>
    public sealed class AttributionJoueur
    {
        public string Pseudo { get; }
        public IReadOnlyList<DefinitionCarte> Cartes { get; }

        public AttributionJoueur(string pseudo, params DefinitionCarte[] cartes)
        {
            Pseudo = pseudo;
            Cartes = cartes;
        }
    }

    public enum TypeDecision { ChasseurDoitTirer, MaireDoitTransmettre }

    /// <summary>Une décision que le MJ doit saisir avant de continuer la partie.</summary>
    public sealed class DecisionEnAttente
    {
        public TypeDecision Type { get; }
        public Joueur Joueur { get; }
        public DecisionEnAttente(TypeDecision type, Joueur joueur) { Type = type; Joueur = joueur; }
        public override string ToString() => Type + " : " + Joueur;
    }

    /// <summary>Une carte que la Voyante a regardée, pour la lui rappeler plus tard.</summary>
    public sealed class Vision
    {
        public int Nuit { get; }
        public Joueur Voyante { get; }
        public Joueur Cible { get; }
        public DefinitionCarte Carte { get; }
        public Vision(int nuit, Joueur voyante, Joueur cible, DefinitionCarte carte)
        { Nuit = nuit; Voyante = voyante; Cible = cible; Carte = carte; }
    }

    /// <summary>Ce que le Renard a senti une nuit, pour le lui rappeler plus tard.</summary>
    public sealed class Flair
    {
        public int Nuit { get; }
        public Joueur Renard { get; }
        public Joueur Cible { get; }
        public bool Loup { get; }
        public Flair(int nuit, Joueur renard, Joueur cible, bool loup)
        { Nuit = nuit; Renard = renard; Cible = cible; Loup = loup; }
    }

    public sealed class EntreeJournal
    {
        public string Moment { get; }
        public string Texte { get; }

        /// <summary>Le rôle qui a agi, pour illustrer la ligne (ou null).</summary>
        public DefinitionCarte Role { get; }

        /// <summary>Un joueur n'a plus aucune carte : l'écran montre cette ligne, avec son nom et ses rôles, en rouge.</summary>
        public bool EstUneMort { get; }

        public EntreeJournal(string moment, string texte, DefinitionCarte role = null, bool estUneMort = false)
        { Moment = moment; Texte = texte; Role = role; EstUneMort = estUneMort; }
        public override string ToString() => Moment + " – " + Texte;
    }

    public sealed class RegleException : Exception
    {
        public RegleException(string message) : base(message) { }
    }

    /// <summary>
    /// État complet d'une partie, détenu par l'hôte (le MJ). Toutes les règles passent par ici.
    /// « Maire », dans le code, est ce que l'application appelle partout le Capitaine : renommer les fichiers laisserait
    /// les anciens à côté des nouveaux dans le projet Unity de Coline.
    /// </summary>
    public sealed partial class Partie
    {
        public const int JoueursMax = 18;

        /// <summary>Minimum fixé par Coline : 4 joueurs en CBEA (deux vies chacun), 6 en classique.</summary>
        public static int JoueursMin(Variante variante) => variante == Variante.CBEA ? 4 : 6;

        public Variante Variante { get; }
        public OptionsPartie Options { get; }
        public IReadOnlyList<Joueur> Joueurs { get; }

        /// <summary>Cartes non distribuées (le Voleur peut en prendre une).</summary>
        public IReadOnlyList<DefinitionCarte> CartesHorsJeu => horsJeu;
        readonly List<DefinitionCarte> horsJeu;

        /// <summary>Cartes en trop, non tirées à la distribution : elles ne servent plus à personne, pas même au Voleur.</summary>
        public IReadOnlyList<DefinitionCarte> CartesEcartees { get; }

        public int NumeroNuit { get; private set; }
        public int NombreVotesEffectues { get; private set; }

        /// <summary>
        /// Le maire sert seulement à départager une égalité. Toujours vrai dans les parties lancées par l'application.
        /// </summary>
        public bool AvecMaire => Options.ModeEgalite == ModeEgalite.MaireTranche;

        public Joueur Maire { get; private set; }
        public bool MaireDejaElu { get; private set; }

        public Joueur Amoureux1 { get; internal set; }
        public Joueur Amoureux2 { get; internal set; }
        public Joueur EnfantSauvage { get; internal set; }
        public Joueur Mentor { get; internal set; }

        public bool PotionVieUtilisee { get; internal set; }
        public bool PotionMortUtilisee { get; internal set; }
        public bool JugeBegueAUtiliseSonPouvoir { get; private set; }

        /// <summary>L'Infecte père des loups a tenté son unique infection, réussie ou non.</summary>
        public bool InfectionUtilisee { get; internal set; }

        /// <summary>Le joueur infecté (null si l'infection n'a pas eu lieu ou a échoué).</summary>
        public Joueur VictimeInfectee { get; internal set; }

        /// <summary>Le loup blessé par l'épée du Chevalier : il perdra une carte au prochain réveil (null sinon).</summary>
        public Joueur LoupBlesse { get; internal set; }

        /// <summary>L'Ancien a déjà résisté à une attaque des loups. Seul le MJ le sait.</summary>
        public bool AncienAResiste { get; internal set; }

        /// <summary>Le village a tué l'Ancien : tous ceux qui n'étaient pas des loups ont perdu leur Pouvoir (voir Joueur.SansPouvoir).</summary>
        public bool PouvoirsEteints { get; private set; }

        /// <summary>
        /// Un autre loup est éliminé (plus aucune carte) : le Grand méchant loup ne se réveille plus une seconde fois.
        /// </summary>
        public bool SecondReveilPerdu => Joueurs.Any(j => !j.EstEnJeu && j.EstOuEtaitLoup);

        /// <summary>Le Renard n'a senti aucun loup : il ne flaire plus jusqu'à la fin de la partie.</summary>
        public bool FlairPerdu { get; internal set; }

        public IReadOnlyList<Flair> Flairs => flairs;
        internal readonly List<Flair> flairs = new List<Flair>();

        public Joueur DernierProtege { get; internal set; }
        public Joueur DerniereCibleGourgandine { get; internal set; }

        /// <summary>Joueur désigné par le Corbeau la nuit dernière (+2 voix au vote du jour).</summary>
        public Joueur MarqueCorbeau { get; internal set; }

        public IReadOnlyList<Vision> Visions => visions;
        internal readonly List<Vision> visions = new List<Vision>();

        public bool AngeAGagne { get; private set; }

        public IReadOnlyList<DecisionEnAttente> DecisionsEnAttente => decisions;
        readonly List<DecisionEnAttente> decisions = new List<DecisionEnAttente>();

        public IReadOnlyList<EntreeJournal> Journal => journal;
        readonly List<EntreeJournal> journal = new List<EntreeJournal>();

        /// <summary>Nuit en cours, null le jour.</summary>
        public Nuit NuitEnCours { get; private set; }

        public Partie(Variante variante, OptionsPartie options,
            IEnumerable<AttributionJoueur> attributions, IEnumerable<DefinitionCarte> cartesHorsJeu = null,
            IEnumerable<DefinitionCarte> cartesEcartees = null)
        {
            Variante = variante;
            Options = options ?? new OptionsPartie();
            horsJeu = cartesHorsJeu?.ToList() ?? new List<DefinitionCarte>();
            CartesEcartees = cartesEcartees?.ToList() ?? new List<DefinitionCarte>();

            var liste = attributions.ToList();
            if (liste.Count < JoueursMin(variante) || liste.Count > JoueursMax)
                throw new RegleException($"Il faut entre {JoueursMin(variante)} et {JoueursMax} joueurs (ici {liste.Count}).");

            var joueurs = new List<Joueur>();
            for (int i = 0; i < liste.Count; i++)
                joueurs.Add(new Joueur(i, liste[i].Pseudo, i, PreparerCartes(variante, liste[i])));
            Joueurs = joueurs;
        }

        static List<Carte> PreparerCartes(Variante variante, AttributionJoueur a)
        {
            if (variante == Variante.CBEA)
            {
                var race = a.Cartes.Where(c => c.Type == TypeCarte.Race).ToList();
                var pouvoir = a.Cartes.Where(c => c.Type == TypeCarte.Pouvoir).ToList();
                if (a.Cartes.Count != 2 || race.Count != 1 || pouvoir.Count != 1)
                    throw new RegleException($"{a.Pseudo} doit recevoir une carte Race et une carte Pouvoir.");
                // Ordre de perte : le Pouvoir tombe toujours en premier.
                return new List<Carte> { new Carte(pouvoir[0]), new Carte(race[0]) };
            }
            if (a.Cartes.Count != 1)
                throw new RegleException($"{a.Pseudo} doit recevoir une seule carte en variante classique.");
            return new List<Carte> { new Carte(a.Cartes[0]) };
        }

        public IEnumerable<Joueur> JoueursEnJeu => Joueurs.Where(j => j.EstEnJeu);

        /// <summary>
        /// Le joueur qui peut se servir de cette carte : celui qui l'a encore, ou le Fossoyeur s'il l'a
        /// déterrée. Un joueur puni par la mort de l'Ancien ne peut plus se servir de son Pouvoir.
        /// </summary>
        public Joueur JoueurAvecCarte(string idCarte) =>
            Joueurs.FirstOrDefault(j => j.AEncore(idCarte) && !(j.SansPouvoir && EstPouvoir(j, idCarte)))
            ?? Joueurs.FirstOrDefault(j => j.ADeterre(idCarte) && !j.SansPouvoir);

        /// <summary>Le joueur puni qui a encore ce Pouvoir sans pouvoir s'en servir (null sinon).</summary>
        internal Joueur PuniAvecPouvoir(string idCarte) =>
            Joueurs.FirstOrDefault(j => j.SansPouvoir && ((j.AEncore(idCarte) && EstPouvoir(j, idCarte)) || j.ADeterre(idCarte)));

        /// <summary>Quelqu'un a encore cette carte ou l'a déterrée, qu'il puisse s'en servir ou non.</summary>
        public bool EstEncoreLa(string idCarte) => JoueurAvecCarte(idCarte) != null || PuniAvecPouvoir(idCarte) != null;

        static bool EstPouvoir(Joueur j, string idCarte) =>
            j.Cartes.Any(c => c.Definition.Id == idCarte && c.Definition.Type == TypeCarte.Pouvoir);

        /// <summary>
        /// Les Pouvoirs perdus que le Fossoyeur peut déterrer. Cupidon et le Voleur ne servent que la
        /// 1re nuit : impossible de les déterrer.
        /// </summary>
        public IReadOnlyList<DefinitionCarte> PouvoirsADeterrer => Joueurs.SelectMany(j => j.Cartes)
            .Where(c => c.Perdue && c.Definition.Type == TypeCarte.Pouvoir)
            .Select(c => c.Definition)
            .Where(d => d.Id != IdsCartes.Cupidon && d.Id != IdsCartes.Voleur && d.Id != IdsCartes.Fossoyeur)
            .Distinct().ToList();

        public Joueur AmoureuxDe(Joueur j)
        {
            if (j == Amoureux1) return Amoureux2;
            if (j == Amoureux2) return Amoureux1;
            return null;
        }

        /// <summary>Camp qui compte pour la victoire, à cet instant.</summary>
        public Camp CampActuel(Joueur j)
        {
            if (j.EstDevenuLoup) return Camp.Loups;
            // En classique, un joueur qui n'a qu'une carte Pouvoir est du camp du village.
            if (j.Race == null) return Camp.Village;
            if (j.Race.Definition.Id == IdsCartes.ChienLoup) return j.ChoisitLoup == true ? Camp.Loups : Camp.Village;
            // L'Enfant sauvage est villageois tant qu'il n'est pas devenu loup.
            if (j.Race.Definition.Id == IdsCartes.EnfantSauvage) return Camp.Village;
            if (j.Race.Definition.Id == IdsCartes.Ange && NombreVotesEffectues > 0 && !AngeAGagne)
                return Camp.Village;
            return j.Race.Definition.Camp;
        }

        // ------------------------------------------------------------------
        // Journal

        string MomentActuel => NuitEnCours != null ? "Nuit " + NumeroNuit : "Jour " + Math.Max(NumeroNuit, 1);

        internal void Noter(string texte, DefinitionCarte role = null) => journal.Add(new EntreeJournal(MomentActuel, texte, role));

        void NoterSiMort(Joueur j)
        {
            if (j.EstEnJeu) return;
            var roles = string.Join(" et ", j.Cartes.OrderBy(c => c.Definition.Type).Select(c => c.Definition.Nom));
            journal.Add(new EntreeJournal(MomentActuel, $"{j} ({roles}) est mort.", estUneMort: true));
        }

        // ------------------------------------------------------------------
        // Déroulé

        public Nuit CommencerNuit()
        {
            ExigerAucuneDecisionEnAttente();
            if (NuitEnCours != null) throw new RegleException("Une nuit est déjà en cours.");
            NumeroNuit++;
            MarqueCorbeau = null;
            NuitEnCours = new Nuit(this, NumeroNuit);
            Noter("Le village s'endort.");
            return NuitEnCours;
        }

        internal void TerminerNuit()
        {
            NuitEnCours = null;
        }

        void ExigerAucuneDecisionEnAttente()
        {
            if (decisions.Count > 0)
                throw new RegleException("Le MJ doit d'abord saisir : " + string.Join(", ", decisions));
        }

        void ExigerJour()
        {
            if (NuitEnCours != null) throw new RegleException("Impossible pendant la nuit.");
        }

        // ------------------------------------------------------------------
        // Perte de cartes

        /// <summary>
        /// Le joueur perd sa prochaine carte (Pouvoir d'abord, puis Race), avec toutes
        /// les conséquences : amoureux, Chasseur, Enfant sauvage, carte Maire.
        /// </summary>
        internal void PerdreUneCarte(Joueur j, string cause, bool propagerAuxAmoureux = true)
        {
            if (!j.EstEnJeu) return;
            var carte = j.ProchaineCarteAPerdre;
            carte.Perdue = true;
            Noter($"{j} perd sa carte {carte.Definition.Nom} ({cause}).");
            NoterSiMort(j);

            ApresPerte(j, carte);

            if (!propagerAuxAmoureux) return;
            var aime = AmoureuxDe(j);
            if (aime == null || !aime.EstEnJeu) return;

            if (!j.EstEnJeu)
            {
                PerdreToutesSesCartes(aime, "amoureux éliminé");
                return;
            }
            PerdreUneCarte(aime, "amoureux touché", propagerAuxAmoureux: false);
            if (!aime.EstEnJeu && j.EstEnJeu)
                PerdreToutesSesCartes(j, "amoureux éliminé");
        }

        void PerdreToutesSesCartes(Joueur j, string cause)
        {
            while (j.EstEnJeu) PerdreUneCarte(j, cause, propagerAuxAmoureux: false);
        }

        /// <summary>
        /// Combien de cartes chaque joueur perdrait avec ces attaques, amoureux compris, sans rien appliquer.
        /// Suit la même règle que <see cref="PerdreUneCarte"/>.
        /// </summary>
        public Dictionary<Joueur, int> CartesPerduesParAttaques(IEnumerable<Joueur> attaques)
        {
            var reste = Joueurs.ToDictionary(j => j, j => j.CartesRestantes);
            foreach (var j in attaques)
            {
                if (reste[j] == 0) continue;
                reste[j]--;
                var aime = AmoureuxDe(j);
                if (aime == null || reste[aime] == 0) continue;
                reste[aime]--;
                // Dès que l'un des deux n'a plus de carte, l'autre perd toutes les siennes.
                if (reste[j] == 0 || reste[aime] == 0) reste[j] = reste[aime] = 0;
            }
            return Joueurs.Where(j => reste[j] < j.CartesRestantes).ToDictionary(j => j, j => j.CartesRestantes - reste[j]);
        }

        /// <summary>
        /// Une perte due au village (vote ou tir du Chasseur ; la potion de mort passe par l'aube). L'Ancien en
        /// meurt du premier coup, même avec ses deux cartes, puis les pouvoirs s'éteignent.
        /// </summary>
        void PerdreParLeVillage(Joueur j, string cause)
        {
            bool ancien = j.AEncore(IdsCartes.Ancien);
            PerdreUneCarte(j, cause);
            if (!ancien) return;
            while (j.EstEnJeu) PerdreUneCarte(j, cause);
            EteindreLesPouvoirs();
        }

        internal static bool VaPerdreSaCarteAncien(Joueur j) => j.ProchaineCarteAPerdre?.Definition.Id == IdsCartes.Ancien;

        /// <summary>
        /// Punition : les Pouvoirs de tous ceux qui ne sont pas des loups à cet instant ne marchent plus. Elle est
        /// définitive : devenir loup plus tard ne les rend pas.
        /// </summary>
        internal void EteindreLesPouvoirs()
        {
            if (PouvoirsEteints) return;
            PouvoirsEteints = true;
            foreach (var j in Joueurs) j.SansPouvoir = !j.EstOuEtaitLoup;
            Noter("Le village a tué l'Ancien : les villageois perdent leurs pouvoirs, les loups gardent les leurs.",
                NuitEnCours != null ? CatalogueCartes.Ancien : null); // le jour, ce n'est pas un fait de la nuit
        }

        void ApresPerte(Joueur j, Carte carte)
        {
            // Le Chasseur est un pouvoir de jour : il tire au matin, même s'il était bloqué.
            bool chasseur = carte.Definition.Id == IdsCartes.Chasseur
                || (carte.Definition.Id == IdsCartes.Fossoyeur && j.PouvoirDeterre?.Id == IdsCartes.Chasseur);
            if (chasseur && !j.SansPouvoir)
                decisions.Add(new DecisionEnAttente(TypeDecision.ChasseurDoitTirer, j));

            if (j.EstEnJeu) return;

            if (Mentor == j && EnfantSauvage != null && EnfantSauvage.EstEnJeu && !EnfantSauvage.EstDevenuLoup)
            {
                EnfantSauvage.EstDevenuLoup = true;
                Noter($"{EnfantSauvage} (Enfant sauvage) devient Loup-Garou.");
            }

            if (Maire == j)
                decisions.Add(new DecisionEnAttente(TypeDecision.MaireDoitTransmettre, j));
        }

        /// <summary>Le Chasseur désigne le joueur qui perd une carte avec lui.</summary>
        public void ChasseurTire(Joueur cible)
        {
            var d = decisions.FirstOrDefault(x => x.Type == TypeDecision.ChasseurDoitTirer);
            if (d == null) throw new RegleException("Aucun Chasseur ne doit tirer.");
            if (cible == d.Joueur) throw new RegleException("Le Chasseur doit désigner un autre joueur.");
            if (!cible.EstEnJeu) throw new RegleException($"{cible} n'est plus en jeu.");
            decisions.Remove(d);
            Noter($"{d.Joueur} (Chasseur) tire sur {cible}.");
            PerdreParLeVillage(cible, "tir du Chasseur");
        }

        // ------------------------------------------------------------------
        // Maire

        public ElectionMaire CommencerElectionMaire()
        {
            ExigerJour();
            ExigerAucuneDecisionEnAttente();
            VerifierElectionPossible();
            return new ElectionMaire(this);
        }

        void VerifierElectionPossible()
        {
            if (!AvecMaire) throw new RegleException("Il n'y a pas de Capitaine dans cette partie : une égalité n'élimine personne.");
            if (MaireDejaElu) throw new RegleException("Le Capitaine a déjà été élu.");
            if (NumeroNuit < 1) throw new RegleException("Le Capitaine est élu après la première nuit.");
        }

        public void ElireMaire(Joueur j)
        {
            ExigerJour();
            VerifierElectionPossible();
            if (!j.EstEnJeu || !j.PeutEtreMaire) throw new RegleException($"{j} ne peut pas être Capitaine.");
            Maire = j;
            MaireDejaElu = true;
            Noter($"{j} est élu Capitaine.");
        }

        /// <summary>Le maire (éliminé ou destitué) donne la carte Maire au joueur de son choix.</summary>
        public void TransmettreMaire(Joueur successeur)
        {
            var d = decisions.FirstOrDefault(x => x.Type == TypeDecision.MaireDoitTransmettre);
            if (d == null) throw new RegleException("Le Capitaine n'a pas à transmettre sa carte.");
            if (successeur == d.Joueur || !successeur.EstEnJeu || !successeur.PeutEtreMaire)
                throw new RegleException($"{successeur} ne peut pas recevoir la carte de Capitaine.");
            decisions.Remove(d);
            Maire = successeur;
            Noter($"{d.Joueur} donne la carte de Capitaine à {successeur}.");
        }

        // ------------------------------------------------------------------
        // Vote

        public Vote CommencerVote()
        {
            ExigerJour();
            ExigerAucuneDecisionEnAttente();
            if (NumeroNuit < 1) throw new RegleException("Le premier vote a lieu après la première nuit.");
            if (AvecMaire && !MaireDejaElu) throw new RegleException("Il faut d'abord élire le Capitaine.");
            return new Vote(this);
        }

        /// <summary>
        /// Applique le résultat d'un vote : le joueur désigné perd une carte
        /// (sauf l'Idiot du village). En vote physique, le MJ appelle directement cette méthode.
        /// </summary>
        public void EliminerParVote(Joueur j)
        {
            ExigerJour();
            ExigerAucuneDecisionEnAttente();
            if (AvecMaire && !MaireDejaElu) throw new RegleException("Il faut d'abord élire le Capitaine.");
            if (!j.EstEnJeu) throw new RegleException($"{j} n'est plus en jeu.");
            bool premierVote = NombreVotesEffectues == 0;
            NombreVotesEffectues++;
            Noter($"Le village vote contre {j}.");
            // L'Ange gagne dès qu'il est désigné au premier vote, même si sa carte Idiot lui évite de
            // perdre une carte (réponse de Coline).
            bool angeGagne = premierVote && j.Race != null && j.Race.Definition.Id == IdsCartes.Ange && !j.Race.Perdue
                && !j.EstDevenuLoup; // infecté, il gagne avec les loups

            // L'immunité ne joue qu'une fois dans la partie, même si le Fossoyeur déterre ensuite la carte Idiot.
            if (JoueurAvecCarte(IdsCartes.IdiotDuVillage) == j && Joueurs.All(x => x.PeutVoter))
            {
                j.PeutVoter = false;
                j.PeutEtreMaire = false;
                Noter($"{j} est l'Idiot du village : il ne perd aucune carte mais ne vote plus.");
                if (Maire == j) decisions.Add(new DecisionEnAttente(TypeDecision.MaireDoitTransmettre, j));
            }
            else PerdreParLeVillage(j, "vote du village");

            if (angeGagne)
            {
                AngeAGagne = true;
                Noter($"{j} était l'Ange et gagne la partie.");
            }
        }

        public void VoteSansElimination(string raison = "Égalité")
        {
            ExigerJour();
            NombreVotesEffectues++;
            Noter(raison + " : personne n'est éliminé.");
        }

        public void JugeBegueDemandeUnSecondVote()
        {
            ExigerJour();
            if (JoueurAvecCarte(IdsCartes.JugeBegue) == null)
                throw new RegleException("Aucun joueur n'a encore la carte Juge bègue.");
            if (JugeBegueAUtiliseSonPouvoir) throw new RegleException("Le Juge bègue a déjà utilisé son pouvoir.");
            JugeBegueAUtiliseSonPouvoir = true;
            Noter("Le Juge bègue demande un second vote aujourd'hui.");
        }

        // ------------------------------------------------------------------
        // Corrections manuelles du MJ (sans effet en chaîne)

        public void RetirerCarteManuellement(Joueur j)
        {
            if (!j.EstEnJeu) throw new RegleException($"{j} n'a plus de carte.");
            var c = j.ProchaineCarteAPerdre;
            c.Perdue = true;
            Noter($"Correction du MJ : {j} perd {c.Definition.Nom}.");
            NoterSiMort(j);
        }

        public void RendreCarteManuellement(Joueur j)
        {
            var c = j.Cartes.LastOrDefault(x => x.Perdue);
            if (c == null) throw new RegleException($"{j} n'a perdu aucune carte.");
            c.Perdue = false;
            // L'Ancien n'est finalement pas éliminé : les pouvoirs marchent de nouveau.
            if (c.Definition.Id == IdsCartes.Ancien)
            {
                PouvoirsEteints = false;
                foreach (var x in Joueurs) x.SansPouvoir = false;
            }
            Noter($"Correction du MJ : {j} récupère {c.Definition.Nom}.");
        }

        internal void EchangerAvecHorsJeu(Joueur voleur, DefinitionCarte prise)
        {
            if (!horsJeu.Contains(prise)) throw new RegleException($"{prise} n'est pas une carte hors jeu.");
            // CBEA : seulement un Pouvoir contre un Pouvoir. Classique : n'importe quelle carte.
            if (Variante == Variante.CBEA && prise.Type != TypeCarte.Pouvoir)
                throw new RegleException("Le Voleur ne peut prendre qu'une carte Pouvoir.");
            var carte = Variante == Variante.CBEA ? voleur.Pouvoir : voleur.Cartes[0];
            var rendue = carte.Definition;
            horsJeu.Remove(prise);
            horsJeu.Add(rendue);
            carte.Definition = prise;
        }
    }
}
