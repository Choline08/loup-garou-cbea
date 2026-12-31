using System;
using System.Collections.Generic;
using System.Linq;
using LoupGarou.Moteur;

namespace LoupGarou.MJ
{
    public enum Phase { Nuit, Aube, Jour, Fin }

    /// <summary>Ce qu'il reste à faire pendant la journée, dans l'ordre.</summary>
    public enum EtapeJour
    {
        /// <summary>Un Chasseur doit tirer, ou un maire doit transmettre sa carte.</summary>
        Decision,
        /// <summary>Après la 1re nuit, avant le premier vote d'élimination.</summary>
        ElectionMaire,
        Vote,
        /// <summary>Tous les votes du jour sont faits : on peut passer à la nuit.</summary>
        FinDeJour,
    }

    /// <summary>Ce que le MJ doit saisir pour une étape de la nuit.</summary>
    public enum TypeSaisie
    {
        /// <summary>Rien à saisir : le MJ réveille le rôle puis passe à la suite.</summary>
        Aucune,
        UnJoueur,
        DeuxJoueurs,
        CarteHorsJeu,
        Sorciere,
        /// <summary>Chien-loup : villageois ou loup.</summary>
        Camp,
        /// <summary>Infecte père des loups : infecter la victime, ou non.</summary>
        Infection,
        /// <summary>Fossoyeur : un Pouvoir perdu à déterrer.</summary>
        CartePerdue,
    }

    /// <summary>Le décompte d'un vote validé, sans dire qui a voté pour qui.</summary>
    public sealed class VoixDuVote
    {
        public int Numero { get; }
        public bool EstElection { get; }

        /// <summary>Du plus grand nombre de voix au plus petit.</summary>
        public IReadOnlyList<KeyValuePair<Joueur, int>> Voix { get; }
        public int Abstentions { get; }

        internal VoixDuVote(int numero, Urne urne)
        {
            Numero = numero;
            EstElection = urne is ElectionMaire;
            Voix = urne.CompterLesVoix().OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key.Place).ToList();
            Abstentions = urne.Abstentions.Count;
        }
    }

    /// <summary>Le choix saisi par le MJ pour une étape de la nuit.</summary>
    public sealed class ChoixEtape
    {
        public Joueur Joueur1 { get; set; }
        public Joueur Joueur2 { get; set; }
        public DefinitionCarte Carte { get; set; }
        /// <summary>Sorcière : utilise la potion de vie sur la victime des loups.</summary>
        public bool Sauver { get; set; }
        /// <summary>Sorcière : la victime à sauver, s'il y en a deux (null = celle des loups).</summary>
        public Joueur Victime { get; set; }
        /// <summary>Chien-loup : il choisit d'être un loup (sinon, un simple villageois).</summary>
        public bool DevenirLoup { get; set; }
        /// <summary>Infecte père des loups : infecte la victime au lieu de l'éliminer.</summary>
        public bool Infecter { get; set; }
    }

    /// <summary>Ce que le Voleur ou le Fossoyeur a choisi sur son téléphone, avant la validation du MJ.</summary>
    public sealed class ChoixDeCarte
    {
        /// <summary>La carte à prendre, ou null s'il garde la sienne (Voleur) ou attend (Fossoyeur).</summary>
        public DefinitionCarte Carte { get; }
        internal ChoixDeCarte(DefinitionCarte carte) { Carte = carte; }
    }

    /// <summary>
    /// Guide le MJ pas à pas pendant une partie hors ligne : ordre de réveil, saisie des choix,
    /// aube, décisions du jour, élection du maire, votes et victoire.
    /// Classe en C# pur, sans Unity : l'écran (aujourd'hui OnGUI, plus tard une vraie interface)
    /// ne fait qu'afficher ce qu'elle expose et appeler ses méthodes.
    /// </summary>
    public sealed class PiloteMJ
    {
        public Partie Partie { get; }
        readonly Random hasard;

        public Phase Phase { get; private set; }

        /// <summary>Dernier message d'erreur de règle (ou null), à afficher au MJ.</summary>
        public string Erreur { get; private set; }

        public PiloteMJ(Partie partie, Random hasard = null)
        {
            Partie = partie ?? throw new ArgumentNullException(nameof(partie));
            this.hasard = hasard ?? new Random();
            CommencerNuit();
        }

        // ==================================================================
        // Distribution

        /// <summary>
        /// Faux tant que les joueurs découvrent leurs cartes ; la première nuit est prête, mais le
        /// village ne dort pas encore.
        /// </summary>
        public bool DistributionTerminee { get; private set; }

        /// <summary>Tout le monde a vu ses cartes : le village s'endort.</summary>
        public void TerminerDistribution()
        {
            if (!DistributionTerminee) Agir("le village s'endort", () => DistributionTerminee = true);
        }

        /// <summary>Exécute une action du moteur ; une règle enfreinte devient un message pour le MJ.</summary>
        bool Essayer(Action action)
        {
            try
            {
                action();
                Erreur = null;
                return true;
            }
            catch (RegleException e)
            {
                Erreur = e.Message;
                return false;
            }
        }

        public void EffacerErreur() => Erreur = null;

        // ==================================================================
        // Annuler

        sealed class ActionFaite
        {
            public string Libelle;
            public Action Remettre;
        }

        readonly Stack<ActionFaite> faites = new Stack<ActionFaite>();

        /// <summary>Ce que le bouton « Annuler » annulerait (null s'il n'y a rien à annuler).</summary>
        public string DerniereAction => faites.Count == 0 ? null : faites.Peek().Libelle;

        /// <summary>
        /// Annule la dernière action du MJ, avec toutes ses conséquences. On peut remonter ainsi jusqu'au
        /// début de la partie.
        /// </summary>
        public bool Annuler()
        {
            if (faites.Count == 0) { Erreur = "Il n'y a rien à annuler."; return false; }
            faites.Pop().Remettre();
            Erreur = null;
            return true;
        }

        /// <summary>
        /// Exécute une action du MJ que l'on pourra annuler. Si une règle l'interdit, rien n'est changé.
        /// </summary>
        bool Agir(string libelle, Action action)
        {
            var remettre = Memoriser();
            if (!Essayer(action))
            {
                remettre();
                return false;
            }
            faites.Push(new ActionFaite { Libelle = libelle, Remettre = remettre });
            return true;
        }

        /// <summary>
        /// Retient l'état de la partie et de l'écran du MJ. Ne reviennent jamais en arrière : les numéros de
        /// scrutin et d'annonce, pour que les téléphones voient bien un changement, et les bulletins reçus.
        /// </summary>
        Action Memoriser()
        {
            var partie = Partie.Memoriser();
            Phase phase = Phase, avantFin = phaseAvantFin;
            var vainqueur = Vainqueur;
            bool distribuee = DistributionTerminee, seconde = SecondeQuestion, appele = cartesEnvoyees, ours = OursAGrogne, urneOuverte = ouverte, revelee = FinRevelee;
            int rang = dernierRangTraite, votes = VotesRestantsAujourdhui, debut = debutDeLaNuit;
            int? annonceDuVote = voteAnnonce;
            var info = InfoAMontrer;
            var carte = CarteAMontrer;
            var regarde = JoueurRegarde;
            var vol = ChoixRecu;
            var aube = AubeProposee;
            var pertes = PertesDeLAube;
            var resultat = DernierResultat;
            var duJour = annonces.ToArray();
            var vote = VoteEnCours;
            var election = Election;
            var remettreElection = election?.Memoriser();

            return () =>
            {
                partie();
                Phase = phase;
                phaseAvantFin = avantFin;
                Vainqueur = vainqueur;
                DistributionTerminee = distribuee;
                SecondeQuestion = seconde;
                cartesEnvoyees = appele;
                OursAGrogne = ours;
                ouverte = urneOuverte;
                FinRevelee = revelee;
                dernierRangTraite = rang;
                VotesRestantsAujourdhui = votes;
                debutDeLaNuit = debut;
                voteAnnonce = annonceDuVote;
                InfoAMontrer = info;
                CarteAMontrer = carte;
                JoueurRegarde = regarde;
                ChoixRecu = vol;
                AubeProposee = aube;
                PertesDeLAube = pertes;
                DernierResultat = resultat;
                annonces.Clear();
                annonces.AddRange(duJour);
                VoteEnCours = vote;
                Election = election;
                remettreElection?.Invoke();
            };
        }

        // ==================================================================
        // Nuit

        public Nuit Nuit => Partie.NuitEnCours;

        int dernierRangTraite;

        /// <summary>Information à montrer au rôle réveillé (Voyante) avant de passer à la suite.</summary>
        public string InfoAMontrer { get; private set; }

        /// <summary>Carte que la Voyante vient de regarder, à montrer en plein écran (ou null).</summary>
        public DefinitionCarte CarteAMontrer { get; private set; }

        /// <summary>
        /// Ce que le Renard vient de flairer, à lui montrer : de la validation du MJ jusqu'à « Suivant ». Null sinon.
        /// </summary>
        public Flair ReponseAuRenard =>
            Phase == Phase.Nuit && InfoAMontrer != null && (EtapeCourante?.Role.Id == IdsCartes.Renard
                || (AuFossoyeur && EtapeCourante.Joueurs[0].ADeterre(IdsCartes.Renard))) ? Partie.Flairs.LastOrDefault() : null;

        /// <summary>Joueur dont la Voyante regarde la carte.</summary>
        public Joueur JoueurRegarde { get; private set; }

        /// <summary>Où commence la dernière nuit dans le journal.</summary>
        int debutDeLaNuit;

        /// <summary>Ce que chaque rôle a fait pendant la dernière nuit, dans l'ordre. Pour le MJ seul.</summary>
        public IReadOnlyList<EntreeJournal> FaitsDeLaNuit =>
            Partie.Journal.Skip(debutDeLaNuit).Where(e => e.Role != null).ToList();

        bool CommencerNuit()
        {
            return Essayer(() =>
            {
                int debut = Partie.Journal.Count;
                Partie.CommencerNuit();
                debutDeLaNuit = debut;
                annonces.Clear();
                dernierRangTraite = int.MinValue;
                InfoAMontrer = null;
                CarteAMontrer = null;
                JoueurRegarde = null;
                AubeProposee = null;
                DernierResultat = null;
                cartesEnvoyees = false;
                SecondeQuestion = false;
                ChoixRecu = null;
                Phase = Phase.Nuit;
            });
        }

        int Rang(EtapeReveil e) =>
            (Nuit.EstPremiereNuit ? e.Role.OrdrePremiereNuit : e.Role.OrdreNuitsSuivantes) ?? int.MaxValue;

        /// <summary>
        /// Rôles restant à réveiller cette nuit, dans l'ordre. Recalculé à chaque fois, car la
        /// Gourgandine peut bloquer un rôle et le Voleur changer de carte.
        /// </summary>
        public IReadOnlyList<EtapeReveil> EtapesRestantes =>
            Nuit == null ? new List<EtapeReveil>()
                : Nuit.EtapesDeReveil().Where(e => Rang(e) > dernierRangTraite).ToList();

        /// <summary>Rôle à réveiller maintenant, ou null quand tout le monde est passé.</summary>
        public EtapeReveil EtapeCourante => EtapesRestantes.FirstOrDefault();

        bool AuFossoyeur => EtapeCourante?.Role.Id == IdsCartes.Fossoyeur;

        /// <summary>Le Fossoyeur a répondu à la première question : prendre un pouvoir. Reste la seconde : l'utiliser.</summary>
        public bool SecondeQuestion { get; private set; }

        /// <summary>Ce que le MJ doit saisir maintenant.</summary>
        public TypeSaisie SaisieCourante
        {
            get
            {
                if (!AuFossoyeur) return Saisie(EtapeCourante);
                var f = EtapeCourante.Joueurs[0];
                if (SecondeQuestion)
                    return !f.SansPouvoir && Fossoyeur.DesigneUnJoueur(Partie, f.PouvoirDeterre) ? TypeSaisie.UnJoueur : TypeSaisie.Aucune;
                return Fossoyeur.AidePrendre(Partie, f) == null ? TypeSaisie.CartePerdue : TypeSaisie.Aucune;
            }
        }

        /// <summary>Ce que demande ce rôle. Pour le Fossoyeur, cela dépend de la question : voir <see cref="SaisieCourante"/>.</summary>
        public static TypeSaisie Saisie(EtapeReveil e)
        {
            if (e == null || e.Bloque || e.PourLaForme) return TypeSaisie.Aucune;
            switch (e.Role.Id)
            {
                case IdsCartes.Cupidon: return TypeSaisie.DeuxJoueurs;
                case IdsCartes.Voleur: return TypeSaisie.CarteHorsJeu;
                case IdsCartes.Sorciere: return TypeSaisie.Sorciere;
                case IdsCartes.ChienLoup: return TypeSaisie.Camp;
                case IdsCartes.InfectePereDesLoups: return TypeSaisie.Infection;
                case IdsCartes.Renard:
                case IdsCartes.LoupBlanc:
                case IdsCartes.GrandMechantLoup:
                case IdsCartes.EnfantSauvage:
                case IdsCartes.Gourgandine:
                case IdsCartes.Voyante:
                case IdsCartes.LoupGarou:
                case IdsCartes.Salvateur:
                case IdsCartes.Corbeau:
                    return TypeSaisie.UnJoueur;
                default: return TypeSaisie.Aucune;
            }
        }

        /// <summary>Joueurs que ce rôle peut désigner.</summary>
        public IReadOnlyList<Joueur> Candidats(EtapeReveil e) =>
            e?.Role.Id == IdsCartes.LoupBlanc ? Nuit.CiblesDuLoupBlanc
            : e?.Role.Id == IdsCartes.GrandMechantLoup ? Nuit.CiblesDuGrandMechantLoup : JoueursEnJeu;

        /// <summary>Ce que le MJ doit dire ou faire pour cette étape.</summary>
        public string Consigne(EtapeReveil e)
        {
            if (e == null) return "Tous les rôles sont passés. Calcule le réveil du village.";
            if (e.Role.Id == IdsCartes.Fossoyeur)
                return $"Réveille le Fossoyeur ({e.Joueurs[0]}). Pose-lui toujours les deux questions : il répond par gestes. " +
                       "Ne nomme jamais un pouvoir à voix haute.";
            if (e.PourLaForme && e.Role.Type == TypeCarte.Pouvoir && e.Joueurs[0].SansPouvoir)
                return $"{e.Role.Nom} ({e.Joueurs[0]}) a perdu son pouvoir avec la mort de l'Ancien. Réveille ce joueur pour la forme, " +
                       "sans rien lui demander : la table ne doit pas deviner quels pouvoirs restent aux loups.";
            return ConsigneDuRole(e);
        }

        string ConsigneDuRole(EtapeReveil e)
        {
            var noms = string.Join(", ", e.Joueurs);
            if (e.Bloque)
                return $"{e.Role.Nom} ({noms}) est bloqué par la Gourgandine : réveille-le et indique-lui " +
                       "qu'il ne peut pas utiliser son pouvoir cette nuit.";

            switch (e.Role.Id)
            {
                case IdsCartes.Renard:
                    return e.PourLaForme
                        ? $"Le Renard ({noms}) a perdu son flair. Réveille-le pour la forme, sans rien lui demander : la table ne doit pas le deviner."
                        : $"Le Renard ({noms}) désigne un joueur. L'application regarde ce joueur et ses deux voisins encore en jeu, " +
                          "puis te dit quoi répondre. S'il n'y a aucun loup, il perd son flair. Il peut aussi passer son tour.";
                case IdsCartes.GrandMechantLoup:
                    return !e.PourLaForme
                        ? $"Les autres loups se rendorment. Le Grand méchant loup ({noms}) reste seul éveillé : il désigne une autre victime, ou ne fait rien."
                        : Partie.SecondReveilPerdu
                            ? $"Un autre loup est éliminé : le Grand méchant loup ({noms}) n'attaque plus seul. Réveille-le pour la forme, sans rien lui demander : la table ne doit pas le deviner."
                            : $"Le Grand méchant loup ({noms}) n'a pas d'autre victime possible. Réveille-le pour la forme.";
                case IdsCartes.Necromancien:
                    return $"Réveille le Nécromancien ({noms}). Il pose ses questions aux morts, qui ouvrent les yeux et lui répondent par des gestes : " +
                           string.Join(", ", Partie.Joueurs.Where(j => !j.EstEnJeu)) + ". Rien à saisir.";
                case IdsCartes.LoupBlanc:
                    return e.PourLaForme
                        ? $"Les autres loups se rendorment. Réveille le Loup blanc ({noms}) pour la forme : il n'y a plus d'autre loup à attaquer."
                        : $"Les autres loups se rendorment. Le Loup blanc ({noms}) reste seul éveillé : il peut attaquer un autre loup, ou ne rien faire.";
                case IdsCartes.Cupidon:
                    return $"Cupidon ({noms}) désigne deux amoureux. Touche ensuite l'épaule des amoureux pour qu'ils se reconnaissent.";
                case IdsCartes.Voleur:
                    return Partie.Variante == Variante.CBEA
                        ? $"Le Voleur ({noms}) peut échanger sa carte Pouvoir avec une carte Pouvoir hors jeu."
                        : $"Le Voleur ({noms}) peut échanger sa carte avec une carte hors jeu.";
                case IdsCartes.ChienLoup:
                    return $"Le Chien-loup ({noms}) t'indique en secret s'il veut être un simple villageois ou un Loup-Garou. " +
                           "S'il choisit les loups, il se réveille avec eux dès cette nuit.";
                case IdsCartes.InfectePereDesLoups:
                    return $"Les loups gardent les yeux ouverts. L'Infecte père des loups ({noms}) t'indique s'il infecte {Nuit.VictimeLoups} " +
                           "au lieu de l'éliminer (une seule fois dans la partie).";
                case IdsCartes.EnfantSauvage:
                    return $"L'Enfant sauvage ({noms}) choisit son mentor.";
                case IdsCartes.Gourgandine:
                    var veille = Partie.DerniereCibleGourgandine;
                    return $"La Gourgandine ({noms}) choisit chez qui elle passe la nuit : le pouvoir de ce joueur est bloqué." +
                           (veille != null ? $" Elle ne peut pas rechoisir {veille}." : "") +
                           " Touche l'épaule du joueur choisi, qui garde les yeux fermés : il sait ainsi qu'il est bloqué, même si son rôle ne se réveille pas.";
                case IdsCartes.Voyante:
                    return $"La Voyante ({noms}) désigne un joueur. L'application te dira quelle carte lui montrer.";
                case IdsCartes.LoupGarou:
                    return $"Les loups ({noms}) désignent leur victime." + RappelPetiteFille();
                case IdsCartes.Salvateur:
                    var protege = Partie.DernierProtege;
                    return $"Le Salvateur ({noms}) protège un joueur." +
                           (protege != null ? $" Il ne peut pas reprotéger {protege}." : "");
                case IdsCartes.Sorciere:
                    var victimes = Nuit.VictimesASauver;
                    return $"La Sorcière ({noms}) se réveille. " +
                           (victimes.Count > 1 ? $"Montre-lui les victimes des loups : {string.Join(" et ", victimes)}. Elle ne peut en sauver qu'une. "
                               : victimes.Count == 1 ? $"Montre-lui la victime des loups : {victimes[0]}. " : "Les loups n'ont désigné personne. ") +
                           (Nuit.Infection ? "Ne lui parle pas de l'infection. " : "") +
                           $"Potion de vie : {(Partie.PotionVieUtilisee ? "déjà utilisée" : "disponible")}. " +
                           $"Potion de mort : {(Partie.PotionMortUtilisee ? "déjà utilisée" : "disponible")}.";
                case IdsCartes.Corbeau:
                    return $"Le Corbeau ({noms}) désigne un joueur qui aura deux voix contre lui au vote de demain.";
                case IdsCartes.Soeur:
                    return $"Les sœurs ({noms}) se réveillent et se reconnaissent.";
                case IdsCartes.JugeBegue:
                    return $"Le Juge bègue ({noms}) se réveille et te montre le signe qu'il a choisi. Retiens-le : s'il le " +
                           "refait discrètement pendant un vote, il y aura un second vote ce jour-là (une seule fois dans la partie).";
                case IdsCartes.MontreurOurs:
                    return $"Montreur d'ours ({noms}) : rien à saisir. Au réveil, l'application dira si l'ours grogne.";
                default:
                    return $"Réveille {e.Role.Nom} ({noms}). L'application ne gère pas d'action pour cette carte.";
            }
        }

        /// <summary>Elle n'est jamais appelée : le MJ sait seulement qui a le droit d'espionner les loups.</summary>
        string RappelPetiteFille()
        {
            var espionne = Partie.JoueurAvecCarte(IdsCartes.PetiteFille);
            if (espionne == null || espionne.EstLoup) return "";
            string qui = espionne.ADeterre(IdsCartes.PetiteFille) ? $"{espionne}, qui a déterré la Petite fille," : $"La Petite fille ({espionne})";
            return Nuit.CibleGourgandine == espionne
                ? $" {qui} ne peut pas espionner cette nuit, à cause de la Gourgandine."
                : $" {qui} peut entrouvrir les yeux. Si les loups s'en aperçoivent, ils peuvent choisir ce joueur.";
        }

        /// <summary>Joueurs que le MJ peut désigner (ceux qui ont encore au moins une carte).</summary>
        public IReadOnlyList<Joueur> JoueursEnJeu => Partie.JoueursEnJeu.ToList();

        /// <summary>Cartes hors jeu que le Voleur peut prendre.</summary>
        public IReadOnlyList<DefinitionCarte> CartesPourLeVoleur =>
            Partie.CartesHorsJeu.Where(c => Partie.Variante == Variante.Classique || c.Type == TypeCarte.Pouvoir)
                .Distinct().ToList();

        /// <summary>Les cartes que propose l'étape en cours : hors jeu pour le Voleur, Pouvoirs perdus pour le Fossoyeur.</summary>
        public IReadOnlyList<DefinitionCarte> CartesAuChoix
        {
            get
            {
                switch (SaisieCourante)
                {
                    case TypeSaisie.CarteHorsJeu: return CartesPourLeVoleur;
                    case TypeSaisie.CartePerdue: return Partie.PouvoirsADeterrer;
                    default: return new List<DefinitionCarte>();
                }
            }
        }

        // --- Le Voleur et le Fossoyeur choisissent sur leur téléphone, le MJ valide

        bool cartesEnvoyees;

        /// <summary>
        /// Le joueur qui doit choisir sur son téléphone, ou null. Il n'y en a un qu'entre le moment où le
        /// MJ envoie les cartes et celui où il valide le choix.
        /// </summary>
        public Joueur JoueurQuiChoisit => cartesEnvoyees && PeutChoisirSurTelephone ? EtapeCourante.Joueurs[0] : null;

        /// <summary>Le choix reçu du téléphone, que le MJ doit encore valider (null sinon).</summary>
        public ChoixDeCarte ChoixRecu { get; private set; }

        /// <summary>C'est le tour d'un rôle qui choisit une carte, et il y en a au moins une à proposer.</summary>
        public bool PeutChoisirSurTelephone => DistributionTerminee && Phase == Phase.Nuit && CartesAuChoix.Count > 0;

        /// <summary>
        /// Le Voleur ou le Fossoyeur est réveillé : ses cartes au choix s'affichent sur son téléphone, et pas avant, car
        /// un écran qui s'allume pendant que le village s'endort le trahirait. Sert aussi à le faire rechoisir.
        /// </summary>
        public bool FaireChoisirSurTelephone()
        {
            if (!PeutChoisirSurTelephone) { Erreur = "Aucune carte à faire choisir maintenant."; return false; }
            Erreur = null;
            ChoixRecu = null;
            cartesEnvoyees = true;
            return true;
        }

        /// <summary>
        /// Choix envoyé par le téléphone de ce joueur (carte null = il garde la sienne, ou attend). Rien ne change
        /// avant la validation du MJ. Un choix refusé est ignoré ; un choix reçu ne change plus, sauf si le
        /// MJ fait rechoisir le joueur.
        /// </summary>
        public bool RecevoirChoixDeCarte(Joueur joueur, DefinitionCarte carte)
        {
            if (joueur == null || joueur != JoueurQuiChoisit || ChoixRecu != null) return false;
            if (carte != null && !CartesAuChoix.Contains(carte)) return false;
            ChoixRecu = new ChoixDeCarte(carte);
            return true;
        }

        /// <summary>Le MJ accepte le choix reçu : il s'applique et l'on passe au rôle suivant.</summary>
        public bool ValiderChoixRecu()
        {
            if (JoueurQuiChoisit == null || ChoixRecu == null) { Erreur = "Le joueur n'a pas encore choisi."; return false; }
            return ValiderEtape(new ChoixEtape { Carte = ChoixRecu.Carte });
        }

        /// <summary>
        /// Applique le choix du MJ pour le rôle réveillé. Renvoie faux (avec <see cref="Erreur"/>)
        /// si une règle l'interdit ; le MJ peut alors corriger son choix.
        /// </summary>
        public bool ValiderEtape(ChoixEtape choix)
        {
            var e = EtapeCourante;
            if (e == null || Phase != Phase.Nuit) { Erreur = "Aucun rôle à réveiller."; return false; }
            if (InfoAMontrer != null) { Continuer(); return true; }
            choix ??= new ChoixEtape();

            var type = SaisieCourante;
            bool premiereQuestion = AuFossoyeur && !SecondeQuestion;
            if (type == TypeSaisie.UnJoueur && choix.Joueur1 == null) { Erreur = "Choisis un joueur."; return false; }
            if (type == TypeSaisie.DeuxJoueurs && (choix.Joueur1 == null || choix.Joueur2 == null))
            { Erreur = "Choisis deux joueurs."; return false; }

            return Agir(LibelleDuChoix(e, choix), () =>
            {
                switch (type)
                {
                    case TypeSaisie.DeuxJoueurs:
                        Nuit.CupidonLie(choix.Joueur1, choix.Joueur2);
                        break;
                    case TypeSaisie.CarteHorsJeu:
                        if (choix.Carte != null) Nuit.VoleurEchange(choix.Carte);
                        break;
                    case TypeSaisie.CartePerdue:
                        if (choix.Carte != null) Nuit.FossoyeurDeterre(choix.Carte);
                        break;
                    case TypeSaisie.Camp:
                        Nuit.ChienLoupChoisit(choix.DevenirLoup);
                        break;
                    case TypeSaisie.Infection:
                        if (choix.Infecter) Nuit.InfecterLaVictime();
                        break;
                    case TypeSaisie.Sorciere:
                        // On vérifie les deux potions avant d'en appliquer une.
                        if (choix.Sauver && Partie.PotionVieUtilisee) throw new RegleException("La potion de vie a déjà été utilisée.");
                        if (choix.Joueur1 != null && Partie.PotionMortUtilisee) throw new RegleException("La potion de mort a déjà été utilisée.");
                        if (choix.Sauver) Nuit.SorciereUtilisePotionDeVie(choix.Victime);
                        if (choix.Joueur1 != null) Nuit.SorciereUtilisePotionDeMort(choix.Joueur1);
                        break;
                    case TypeSaisie.UnJoueur:
                        AppliquerUnJoueur(AuFossoyeur ? e.Joueurs[0].PouvoirDeterre.Id : e.Role.Id, choix.Joueur1);
                        break;
                }
                if (premiereQuestion) SecondeQuestion = true;
                else if (InfoAMontrer == null) Suivre(e);
            });
        }

        string LibelleDuChoix(EtapeReveil e, ChoixEtape choix)
        {
            var details = new List<string>();
            if (e.Role.Id == IdsCartes.ChienLoup) details.Add(choix.DevenirLoup ? "loup" : "villageois");
            if (choix.Infecter) details.Add("infection");
            if (choix.Carte != null) details.Add(choix.Carte.Nom);
            if (choix.Sauver) details.Add("potion de vie" + (choix.Victime != null ? $" sur {choix.Victime}" : ""));
            if (choix.Joueur1 != null) details.Add(e.Role.Id == IdsCartes.Sorciere || (AuFossoyeur && e.Joueurs[0].ADeterre(IdsCartes.Sorciere)) ? $"potion de mort sur {choix.Joueur1}" : choix.Joueur1.Pseudo);
            if (choix.Joueur2 != null) details.Add(choix.Joueur2.Pseudo);
            return e.Role.Nom + " : " + (details.Count == 0 ? "aucun choix" : string.Join(" et ", details));
        }

        void AppliquerUnJoueur(string role, Joueur cible)
        {
            string au = AuFossoyeur ? "au Fossoyeur" : "au Renard";
            switch (role)
            {
                case IdsCartes.EnfantSauvage: Nuit.EnfantSauvageChoisitMentor(cible); break;
                case IdsCartes.Gourgandine: Nuit.GourgandineBloque(cible); break;
                case IdsCartes.LoupGarou: Nuit.LoupsChoisissent(cible); break;
                case IdsCartes.Salvateur: Nuit.SalvateurProtege(cible); break;
                case IdsCartes.Corbeau: Nuit.CorbeauDesigne(cible); break;
                case IdsCartes.LoupBlanc: Nuit.LoupBlancAttaque(cible); break;
                case IdsCartes.GrandMechantLoup: Nuit.GrandMechantLoupAttaque(cible); break;
                case IdsCartes.Renard:
                    InfoAMontrer = Nuit.RenardFlaire(cible)
                        ? $"Réponse {au} : OUI, il y a au moins un loup autour de {cible}."
                        : $"Réponse {au} : NON, aucun loup autour de {cible}. Il perd son flair.";
                    break;
                case IdsCartes.Sorciere: Nuit.SorciereUtilisePotionDeMort(cible); break;
                case IdsCartes.Voyante:
                    var vue = Nuit.VoyanteRegarde(cible);
                    CarteAMontrer = vue;
                    JoueurRegarde = cible;
                    InfoAMontrer = $"Montre {(AuFossoyeur ? "au Fossoyeur" : "à la Voyante")} la carte de {cible} : {vue.Nom} ({(vue.Type == TypeCarte.Race ? "Race" : "Pouvoir")}).";
                    break;
            }
        }

        /// <summary>Le rôle réveillé ne fait rien cette nuit (ou est bloqué) : on passe au suivant.</summary>
        public void PasserEtape()
        {
            var e = EtapeCourante;
            if (e == null) return;
            // Après la carte montrée à la Voyante, on passe à la suite : son choix est déjà retenu.
            if (InfoAMontrer != null) Suivre(e);
            else if (AuFossoyeur && !SecondeQuestion) Agir("Fossoyeur : ne prend aucun pouvoir", () => SecondeQuestion = true);
            else Agir(e.Role.Nom + (e.Bloque ? " : bloqué" : SaisieCourante == TypeSaisie.Aucune ? " : réveillé" : " : aucun choix"), () => Suivre(e));
        }

        void Suivre(EtapeReveil e)
        {
            InfoAMontrer = null;
            CarteAMontrer = null;
            JoueurRegarde = null;
            Erreur = null;
            dernierRangTraite = Rang(e);
            SecondeQuestion = false;
        }

        /// <summary>Après avoir montré l'information (Voyante), on passe au rôle suivant.</summary>
        public void Continuer() => PasserEtape();

        // ==================================================================
        // Aube

        /// <summary>Pertes proposées par le moteur, que le MJ vérifie avant de confirmer.</summary>
        public ResultatAube AubeProposee { get; private set; }

        /// <summary>Le grognement de l'ours au dernier réveil.</summary>
        public bool OursAGrogne { get; private set; }

        /// <summary>Joueurs attaqués pendant la dernière nuit (avant les effets en chaîne).</summary>
        public IReadOnlyList<Joueur> PertesDeLAube { get; private set; } = new List<Joueur>();

        public bool CalculerAube()
        {
            if (Phase != Phase.Nuit) return false;
            return Essayer(() =>
            {
                AubeProposee = Nuit.CalculerAube();
                Phase = Phase.Aube;
            });
        }

        /// <summary>
        /// Applique les pertes de la nuit. <paramref name="pertes"/> est la liste vérifiée
        /// (et éventuellement corrigée) par le MJ ; null = la proposition du moteur.
        /// </summary>
        public bool ConfirmerAube(IEnumerable<Joueur> pertes = null)
        {
            if (Phase != Phase.Aube) return false;
            var liste = (pertes ?? AubeProposee.PerdentUneCarte).ToList();
            return Agir("réveil du village", () =>
            {
                var avant = Instantane();
                bool infection = Nuit.Infection;
                var blesse = Partie.LoupBlesse;
                bool eteints = Partie.PouvoirsEteints;
                var r = Nuit.ConfirmerAube(liste);
                OursAGrogne = r.OursGrogne;
                PertesDeLAube = liste;
                AubeProposee = null;
                Phase = Phase.Jour;
                VotesRestantsAujourdhui = 1;

                annonces.Clear();
                var annonce = Annoncer("Au réveil du village", avant, liste, "attaque de la nuit",
                    "Personne n'a perdu de carte cette nuit.", toutesLesCauses: true);
                // Dit aussi quand le Montreur est puni : le silence apprendrait qu'il n'est pas un loup.
                if (Partie.EstEncoreLa(IdsCartes.MontreurOurs))
                    annonce.Lignes.Add(OursAGrogne ? "L'ours grogne !" : "L'ours ne grogne pas.");
                if (Partie.MarqueCorbeau != null && Partie.MarqueCorbeau.EstEnJeu)
                    annonce.Lignes.Add($"Le Corbeau a désigné {Partie.MarqueCorbeau} : deux voix contre lui au vote.");
                // Redit au premier matin : en classique, le Voleur a pu prendre cette carte pendant la nuit.
                var connu = Partie.JoueurAvecCarte(IdsCartes.VillageoisVillageois);
                if (Partie.NumeroNuit == 1 && connu != null)
                    annonce.Lignes.Add($"{connu} est Villageois-villageois : sa carte est visible de tous.");
                AnnoncerLaFinDesPouvoirs(annonce, eteints);
                if (r.AncienResiste != null)
                    annonce.PourLeMJ.Add($"{r.AncienResiste} (Ancien) a résisté à sa première attaque des loups. Ne le lui dis pas.");
                if (blesse != null && liste.Contains(blesse))
                    annonce.PourLeMJ.Add($"L'épée rouillée du Chevalier a fait perdre une carte à {blesse}.");
                if (Partie.LoupBlesse != null)
                    annonce.PourLeMJ.Add($"Le Chevalier a blessé {Partie.LoupBlesse}, premier loup à sa gauche : une carte perdue au prochain réveil.");
                if (infection)
                    annonce.PourLeMJ.Add(r.Infecte != null && r.Infecte.EstDevenuLoup
                        ? $"{r.Infecte} est infecté et devient Loup-Garou. Avant la nuit, laisse à tous le temps d'ouvrir « Mes notes »."
                        : "L'infection a échoué : l'Infecte père des loups ne pourra plus infecter.");
                VerifierVictoire();
            });
        }

        // ==================================================================
        // Annonces : ce que le MJ révèle au village, effets en chaîne compris

        /// <summary>
        /// Une annonce au village, après le réveil, un vote ou un tir du Chasseur. Les lignes se lisent à voix
        /// haute : elles ne disent jamais pourquoi une carte est perdue, car le MJ ne justifie pas ses décisions.
        /// </summary>
        public sealed class Annonce
        {
            public string Titre { get; }
            public List<string> Lignes { get; } = new List<string>();

            /// <summary>Ce que le MJ garde pour lui : la cause des pertes, l'Enfant sauvage devenu loup.</summary>
            public List<string> PourLeMJ { get; } = new List<string>();

            public Annonce(string titre) { Titre = titre; }
        }

        readonly List<Annonce> annonces = new List<Annonce>();

        /// <summary>
        /// Augmente à chaque annonce, le même pour tous : les téléphones signalent alors que « Mes notes »
        /// a pu changer, sans dire chez qui.
        /// </summary>
        public int NumeroAnnonce { get; private set; }

        void Publier(Annonce a)
        {
            annonces.Add(a);
            NumeroAnnonce++;
        }

        /// <summary>Annonces de la journée en cours, dans l'ordre (la première est celle du réveil).</summary>
        public IReadOnlyList<Annonce> AnnoncesDuJour => annonces;

        HashSet<Carte> Instantane() =>
            new HashSet<Carte>(Partie.Joueurs.SelectMany(j => j.Cartes).Where(c => c.Perdue));

        /// <summary>
        /// Compare l'état avant et après une action, et décrit chaque carte perdue, y compris
        /// celles des amoureux (perte en chaîne). Au village, on lit les pertes dans l'ordre des places :
        /// l'ordre ne doit pas trahir qui était visé.
        /// </summary>
        Annonce Annoncer(string titre, HashSet<Carte> avant, IEnumerable<Joueur> vises, string cause, string siRien,
            bool toutesLesCauses = false)
        {
            var a = new Annonce(titre);
            var cibles = vises.Where(j => j != null).ToList();
            var nouvelles = Partie.Joueurs.ToDictionary(j => j, j => j.Cartes.Where(c => c.Perdue && !avant.Contains(c)).ToList());
            var ordre = Partie.Joueurs.OrderBy(j => j.Place).Where(j => nouvelles[j].Count > 0);

            foreach (var j in ordre)
            {
                var aime = Partie.AmoureuxDe(j);
                string pourquoi;
                if (nouvelles[j].Count > 1 && Partie.PouvoirsEteints && cibles.Contains(j) && nouvelles[j].Any(c => c.Definition.Id == IdsCartes.Ancien))
                    pourquoi = "l'Ancien, tué par le village, meurt du premier coup";
                else if (nouvelles[j].Count > 1 && cibles.Count(c => c == j) > 1)
                    pourquoi = "deux attaques dans la nuit";
                else if (cibles.Contains(j))
                    pourquoi = nouvelles[j].Count > 1 && aime != null && !aime.EstEnJeu
                        ? $"{cause}, puis son amoureux {aime} est éliminé"
                        : cause;
                else if (aime != null && nouvelles[aime].Count > 0)
                    pourquoi = aime.EstEnJeu ? $"son amoureux {aime} a perdu une carte" : $"son amoureux {aime} est éliminé";
                else
                    pourquoi = "effet en chaîne";

                var noms = string.Join(" et ", nouvelles[j].Select(c => c.Definition.Nom));
                a.Lignes.Add($"{j} perd {(nouvelles[j].Count > 1 ? "ses cartes" : "sa carte")} {noms}." + (j.EstEnJeu ? "" : $" {j} est éliminé."));
                if (toutesLesCauses || pourquoi != cause) a.PourLeMJ.Add($"{j} perd {noms} : {pourquoi}.");
            }
            var enfant = Partie.EnfantSauvage;
            if (enfant != null && enfant.EstEnJeu && enfant.EstDevenuLoup && enfant != Partie.VictimeInfectee && Partie.Mentor != null
                && !Partie.Mentor.EstEnJeu && nouvelles[Partie.Mentor].Count > 0)
                a.PourLeMJ.Add($"{enfant} (Enfant sauvage) devient Loup-Garou. Avant la nuit, laisse à tous le temps d'ouvrir « Mes notes ».");
            if (a.Lignes.Count == 0 && siRien != null) a.Lignes.Add(siRien);
            Publier(a);
            return a;
        }

        /// <summary>Le village vient de tuer l'Ancien : tout le monde doit savoir que les villageois n'ont plus de pouvoir.</summary>
        void AnnoncerLaFinDesPouvoirs(Annonce a, bool dejaEteints)
        {
            if (Partie.PouvoirsEteints && !dejaEteints)
                a.Lignes.Add("L'Ancien a été tué par le village : tous les villageois perdent leurs pouvoirs jusqu'à la fin de la partie. Les Loups-Garous gardent les leurs.");
        }

        // ==================================================================
        // Jour

        /// <summary>Nombre de votes d'élimination encore à faire aujourd'hui (2 avec le Juge bègue).</summary>
        public int VotesRestantsAujourdhui { get; private set; }

        public EtapeJour EtapeDuJour
        {
            get
            {
                if (Partie.DecisionsEnAttente.Count > 0) return EtapeJour.Decision;
                if (Partie.AvecMaire && !Partie.MaireDejaElu) return EtapeJour.ElectionMaire;
                return VotesRestantsAujourdhui > 0 ? EtapeJour.Vote : EtapeJour.FinDeJour;
            }
        }

        public DecisionEnAttente DecisionCourante => Partie.DecisionsEnAttente.FirstOrDefault();

        /// <summary>Le MJ saisit le choix du Chasseur ou du maire sortant.</summary>
        public bool SaisirDecision(Joueur cible)
        {
            var d = DecisionCourante;
            if (d == null || cible == null) { Erreur = "Choisis un joueur."; return false; }
            return Agir(d.Type == TypeDecision.ChasseurDoitTirer ? $"tir du Chasseur sur {cible}" : $"carte Maire donnée à {cible}", () =>
            {
                if (d.Type == TypeDecision.ChasseurDoitTirer)
                {
                    var avant = Instantane();
                    bool eteints = Partie.PouvoirsEteints;
                    Partie.ChasseurTire(cible);
                    var tir = Annoncer($"Tir du Chasseur ({d.Joueur})", avant, new[] { cible }, "tir du Chasseur", null);
                    AnnoncerLaFinDesPouvoirs(tir, eteints);
                }
                else
                {
                    Partie.TransmettreMaire(cible);
                    var a = new Annonce("Carte Maire");
                    a.Lignes.Add($"{d.Joueur} donne la carte Maire à {cible}.");
                    Publier(a);
                }
                VerifierVictoire();
            });
        }

        // --- Annonce du vote sur les téléphones

        int? voteAnnonce;

        /// <summary>Change dès qu'une élection ou un vote est terminé : l'annonce s'arrête alors toute seule.</summary>
        int VotesTermines => Partie.NombreVotesEffectues + (Partie.MaireDejaElu ? 1 : 0);

        /// <summary>
        /// Le MJ a annoncé le vote (ou l'élection du maire) : les téléphones affichent « Vote en cours ».
        /// L'étape Vote commence dès les débats, d'où ce signal donné par le MJ.
        /// </summary>
        public bool VoteAnnonce
        {
            get => EstMomentDeVoter && (voteAnnonce == VotesTermines || UrneOuverte);
            set => voteAnnonce = value ? VotesTermines : (int?)null;
        }

        bool EstMomentDeVoter =>
            Phase == Phase.Jour && (EtapeDuJour == EtapeJour.Vote || EtapeDuJour == EtapeJour.ElectionMaire);

        // --- Vote dans l'application : une urne, ouverte puis close par le MJ

        /// <summary>L'élection ou le vote en cours dans l'application (null si rien n'est commencé).</summary>
        public Urne Urne => !EstMomentDeVoter ? null
            : EtapeDuJour == EtapeJour.ElectionMaire ? (Urne)Election : VoteEnCours;

        bool ouverte;

        /// <summary>Les téléphones peuvent voter.</summary>
        public bool UrneOuverte => ouverte && Urne != null;

        /// <summary>
        /// Change à chaque nouveau vote et à chaque revote : un bulletin parti trop tard ne compte
        /// pas dans le vote suivant.
        /// </summary>
        public int NumeroScrutin { get; private set; }

        readonly Dictionary<Joueur, int> bulletinsRecus = new Dictionary<Joueur, int>();

        /// <summary>Nombre de bulletins reçus de ce téléphone pour ce scrutin (accusé de réception).</summary>
        public int BulletinsRecus(Joueur votant) => bulletinsRecus.TryGetValue(votant, out var n) ? n : 0;

        /// <summary>Les débats sont finis : ouvre le vote, ou rouvre celui que le MJ vient de clore.</summary>
        public bool OuvrirUrne()
        {
            if (!EstMomentDeVoter) { Erreur = "Aucun vote n'est prévu maintenant."; return false; }
            if (Urne == null && !Agir("ouverture du vote", () =>
                {
                    if (EtapeDuJour == EtapeJour.ElectionMaire) Election = Partie.CommencerElectionMaire();
                    else VoteEnCours = Partie.CommencerVote();
                    NouveauScrutin();
                })) return false;
            ouverte = true;
            return true;
        }

        /// <summary>Dernier vote validé dans l'application aujourd'hui (null sinon).</summary>
        public VoixDuVote DernierResultat { get; private set; }

        void NouveauScrutin()
        {
            NumeroScrutin++;
            bulletinsRecus.Clear();
        }

        /// <summary>Le MJ clôt le vote : plus aucun bulletin n'arrive des téléphones.</summary>
        public void CloreUrne() => ouverte = false;

        /// <summary>
        /// Bulletin envoyé par le téléphone de ce joueur (cible null = abstention). Un bulletin
        /// refusé est ignoré sans message d'erreur : le MJ n'a rien fait de mal.
        /// </summary>
        public bool RecevoirBulletin(Joueur votant, int numeroScrutin, Joueur cible)
        {
            if (!UrneOuverte || numeroScrutin != NumeroScrutin || votant == null) return false;
            try
            {
                if (cible == null) Urne.Abstenir(votant);
                else Urne.Voter(votant, cible);
            }
            catch (RegleException) { return false; }
            bulletinsRecus[votant] = BulletinsRecus(votant) + 1;
            return true;
        }

        /// <summary>Le MJ saisit lui-même un bulletin (joueur sans téléphone) ; cible null = abstention.</summary>
        public bool SaisirBulletin(Joueur votant, Joueur cible) => Urne != null && Essayer(() =>
        {
            if (cible == null) Urne.Abstenir(votant);
            else Urne.Voter(votant, cible);
        });

        /// <summary>Le MJ annule le bulletin d'un joueur.</summary>
        public void RetirerBulletin(Joueur votant) => Urne?.Retirer(votant);

        // --- Élection du maire

        /// <summary>Élection en cours en mode « vote dans l'application » (null sinon).</summary>
        public ElectionMaire Election { get; private set; }

        /// <summary>Vote physique : le MJ saisit directement le joueur élu.</summary>
        public bool ElireMaire(Joueur elu)
        {
            if (elu == null) { Erreur = "Choisis le maire élu."; return false; }
            return Agir($"{elu} élu maire", () => Partie.ElireMaire(elu));
        }

        /// <summary>
        /// Valide le tour d'élection. Renvoie faux s'il faut revoter (égalité au 1er tour) ou si
        /// personne n'a voté ; au 2e tour, une égalité est tranchée au hasard.
        /// </summary>
        public bool ValiderElection()
        {
            if (Election == null) return false;
            Joueur elu = null;
            var resultat = new VoixDuVote(NumeroScrutin, Election);
            if (!Agir("résultat de l'élection", () =>
                {
                    elu = Election.Valider(hasard);
                    ouverte = false;
                    DernierResultat = resultat;
                    if (elu == null) NouveauScrutin();
                    else Election = null;
                })) return false;
            if (elu == null) Erreur = "Égalité : on revote entre les ex aequo.";
            return elu != null;
        }

        // --- Vote d'élimination

        /// <summary>Vote en cours en mode « vote dans l'application » (null sinon).</summary>
        public Vote VoteEnCours { get; private set; }

        /// <summary>Vote physique : le MJ saisit le joueur désigné par le village.</summary>
        public bool EliminerParVote(Joueur designe)
        {
            if (designe == null) { Erreur = "Choisis le joueur désigné par le village."; return false; }
            if (EtapeDuJour != EtapeJour.Vote) { Erreur = "Aucun vote n'est prévu maintenant."; return false; }
            return Agir($"vote contre {designe}", () =>
            {
                var avant = Instantane();
                bool eteints = Partie.PouvoirsEteints;
                Partie.EliminerParVote(designe);
                VotesRestantsAujourdhui--;
                AnnoncerVote(avant, designe, eteints: eteints);
                VerifierVictoire();
            });
        }

        /// <summary>Vote physique avec égalité, option « personne n'est éliminé ».</summary>
        public bool PersonneElimine()
        {
            if (EtapeDuJour != EtapeJour.Vote) { Erreur = "Aucun vote n'est prévu maintenant."; return false; }
            return Agir("égalité au vote", () =>
            {
                Partie.VoteSansElimination();
                VotesRestantsAujourdhui--;
                AnnoncerVote(null, null);
            });
        }

        /// <summary>Le MJ valide le décompte (choixDuMaire si égalité et option « le maire tranche »).</summary>
        public bool ValiderVote(Joueur choixDuMaire = null)
        {
            if (VoteEnCours == null) return false;
            return Agir("résultat du vote", () =>
            {
                var avant = Instantane();
                bool eteints = Partie.PouvoirsEteints;
                var resultat = new VoixDuVote(NumeroScrutin, VoteEnCours);
                bool sansVoix = VoteEnCours.EnTete().Count == 0;
                var vise = VoteEnCours.Valider(choixDuMaire);
                AnnoncerVote(avant, vise, sansVoix, eteints);
                VoteEnCours = null;
                ouverte = false;
                DernierResultat = resultat;
                VotesRestantsAujourdhui--;
                VerifierVictoire();
            });
        }

        void AnnoncerVote(HashSet<Carte> avant, Joueur designe, bool sansVoix = false, bool eteints = false)
        {
            if (designe == null)
            {
                var a = new Annonce("Vote du village");
                a.Lignes.Add((sansVoix ? "Tout le monde s'est abstenu" : "Égalité") + " : personne n'est éliminé.");
                Publier(a);
                return;
            }
            var annonce = Annoncer($"Vote du village contre {designe}", avant, new[] { designe }, "vote du village", null);
            if (annonce.Lignes.Count == 0 && !designe.PeutVoter)
                annonce.Lignes.Add($"{designe} {(designe.ADeterre(IdsCartes.IdiotDuVillage) ? "a le pouvoir de" : "est")} l'Idiot du village : il ne perd aucune carte, mais ne vote plus.");
            AnnoncerLaFinDesPouvoirs(annonce, eteints);
            if (Partie.AngeAGagne) annonce.Lignes.Add($"{designe} était l'Ange : il gagne la partie.");
        }

        /// <summary>Le Juge bègue peut demander un second vote (une fois dans la partie).</summary>
        public bool JugeBeguePeutAgir =>
            Phase == Phase.Jour && !Partie.JugeBegueAUtiliseSonPouvoir && Partie.JoueurAvecCarte(IdsCartes.JugeBegue) != null;

        public bool JugeBegueDemandeUnSecondVote()
        {
            if (Phase != Phase.Jour) return false;
            return Agir("second vote du Juge bègue", () =>
            {
                Partie.JugeBegueDemandeUnSecondVote();
                VotesRestantsAujourdhui++;
            });
        }

        /// <summary>Fin de la journée : le village s'endort.</summary>
        public bool PasserALaNuit()
        {
            if (Phase != Phase.Jour) return false;
            if (EtapeDuJour != EtapeJour.FinDeJour) { Erreur = "Il reste des choses à faire aujourd'hui."; return false; }
            return Agir("fin de la journée", () => CommencerNuit());
        }

        // ==================================================================
        // Corrections du MJ

        public bool RetirerCarte(Joueur j) => Agir($"carte retirée à {j}", () => { Partie.RetirerCarteManuellement(j); VerifierVictoire(); });

        public bool RendreCarte(Joueur j) => Agir($"carte rendue à {j}", () => Partie.RendreCarteManuellement(j));

        // ==================================================================
        // Victoire

        public Victoire Vainqueur { get; private set; } = Victoire.EnCours;
        Phase phaseAvantFin;

        /// <summary>
        /// On attend que le Chasseur ait tiré avant de déclarer un vainqueur, car son tir peut
        /// changer le résultat.
        /// </summary>
        void VerifierVictoire()
        {
            if (Phase == Phase.Fin) return;
            if (Partie.DecisionsEnAttente.Any(d => d.Type == TypeDecision.ChasseurDoitTirer)) return;
            var v = Partie.Vainqueur();
            if (v == Victoire.EnCours) return;
            Vainqueur = v;
            phaseAvantFin = Phase;
            Phase = Phase.Fin;
        }

        /// <summary>Le MJ continue malgré tout (par exemple après une erreur de saisie qu'il va corriger).</summary>
        public void ContinuerMalgreLaVictoire()
        {
            if (Phase != Phase.Fin) return;
            Agir("fin de la partie", () =>
            {
                Phase = phaseAvantFin;
                Vainqueur = Victoire.EnCours;
                FinRevelee = false;
            });
        }

        /// <summary>
        /// Le MJ a montré le vainqueur et toutes les cartes sur les téléphones. Jamais tout seul : si la
        /// victoire vient d'une erreur de saisie, il doit pouvoir la corriger sans avoir tout dévoilé.
        /// </summary>
        public bool FinRevelee { get; private set; }

        public void RevelerLaFin()
        {
            if (Phase == Phase.Fin && !FinRevelee) Agir("fin montrée aux joueurs", () => FinRevelee = true);
        }

        public static string TexteVictoire(Victoire v)
        {
            switch (v)
            {
                case Victoire.Village: return "Le village a gagné : il n'y a plus de loup.";
                case Victoire.Loups: return "Les loups ont gagné : il ne reste que des loups.";
                case Victoire.Amoureux: return "Les amoureux ont gagné : ils sont les derniers en jeu.";
                case Victoire.Ange: return "L'Ange a gagné : il a été désigné au premier vote.";
                case Victoire.LoupBlanc: return "Le Loup blanc a gagné : il est le dernier en jeu.";
                case Victoire.Personne: return "Personne n'a gagné : plus aucun joueur n'est en jeu.";
                default: return "La partie continue.";
            }
        }
    }
}
