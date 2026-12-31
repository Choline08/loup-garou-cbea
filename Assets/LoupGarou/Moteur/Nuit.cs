using System.Collections.Generic;
using System.Linq;

namespace LoupGarou.Moteur
{
    /// <summary>Un rôle que le MJ doit réveiller, avec les joueurs concernés.</summary>
    public sealed class EtapeReveil
    {
        public DefinitionCarte Role { get; }
        public IReadOnlyList<Joueur> Joueurs { get; }

        /// <summary>
        /// Vrai si la Gourgandine bloque ce pouvoir : le joueur est réveillé quand même,
        /// et le MJ lui indique qu'il ne peut pas utiliser son pouvoir.
        /// </summary>
        public bool Bloque { get; }

        /// <summary>
        /// Vrai si ce rôle n'a plus rien à faire, mais que le MJ le réveille quand même : ne plus l'appeler
        /// apprendrait à la table que le Renard a perdu son flair ou que le Fossoyeur a déterré une carte.
        /// </summary>
        public bool PourLaForme { get; }

        public EtapeReveil(DefinitionCarte role, IReadOnlyList<Joueur> joueurs, bool bloque, bool pourLaForme = false)
        {
            PourLaForme = pourLaForme;
            Role = role;
            Joueurs = joueurs;
            Bloque = bloque;
        }

        public override string ToString() => Role.Nom + (Bloque ? " (bloqué)" : "");
    }

    /// <summary>Ce que l'application propose au MJ au réveil du village.</summary>
    public sealed class ResultatAube
    {
        /// <summary>Joueurs attaqués pendant la nuit : une carte perdue chacun. Un joueur y figure deux fois s'il en perd deux.</summary>
        public List<Joueur> PerdentUneCarte { get; } = new List<Joueur>();
        public bool OursGrogne { get; internal set; }

        /// <summary>Le joueur infecté cette nuit : il ne perd pas de carte et devient loup (null sinon).</summary>
        public Joueur Infecte { get; internal set; }

        /// <summary>L'Ancien, s'il résiste cette nuit à sa première attaque des loups (null sinon).</summary>
        public Joueur AncienResiste { get; internal set; }
    }

    /// <summary>
    /// Une nuit : le MJ saisit les choix de chaque rôle, dans l'ordre de réveil,
    /// puis calcule et confirme la résolution de l'aube.
    /// </summary>
    public sealed partial class Nuit
    {
        readonly Partie partie;
        public int Numero { get; }
        public bool EstPremiereNuit => Numero == 1;

        public Joueur CibleGourgandine { get; private set; }
        public Joueur Protege { get; private set; }
        public Joueur VictimeLoups { get; private set; }
        /// <summary>L'Infecte père des loups infecte la victime des loups au lieu de l'éliminer.</summary>
        public bool Infection { get; private set; }
        /// <summary>La seconde victime, désignée par le Grand méchant loup seul.</summary>
        public Joueur VictimeGrandMechantLoup { get; private set; }
        /// <summary>L'autre loup attaqué par le Loup blanc.</summary>
        public Joueur VictimeLoupBlanc { get; private set; }
        /// <summary>La victime que la Sorcière sauve avec sa potion de vie.</summary>
        public Joueur JoueurSauve { get; private set; }
        public bool SorciereSauve => JoueurSauve != null;
        /// <summary>Le Renard a désigné quelqu'un cette nuit.</summary>
        public bool RenardAFlaire { get; private set; }
        public Joueur CibleSorciere { get; private set; }
        public Joueur CibleCorbeau { get; private set; }
        public bool Terminee { get; private set; }

        internal Nuit(Partie partie, int numero)
        {
            this.partie = partie;
            Numero = numero;
        }

        // ------------------------------------------------------------------
        // Ordre de réveil

        /// <summary>
        /// Rôles à réveiller cette nuit, dans l'ordre. Les rôles dont plus personne n'a
        /// la carte sont sautés. À recalculer après le choix de la Gourgandine.
        /// </summary>
        public IReadOnlyList<EtapeReveil> EtapesDeReveil()
        {
            var etapes = new List<EtapeReveil>();
            var definitions = partie.Joueurs.SelectMany(j => j.Cartes).Select(c => c.Definition).Distinct().ToList();
            // Tous les loups se réveillent ensemble, même si personne n'a de carte Loup-garou.
            if (partie.JoueursEnJeu.Any(j => j.EstLoup) && definitions.All(d => d.Id != IdsCartes.LoupGarou))
                definitions.Add(CatalogueCartes.LoupGarou);
            var ordonnees = definitions
                .Select(d => new { d, rang = EstPremiereNuit ? d.OrdrePremiereNuit : d.OrdreNuitsSuivantes })
                .Where(x => x.rang.HasValue)
                .OrderBy(x => x.rang.Value)
                .Select(x => x.d);

            foreach (var role in ordonnees)
            {
                // Puni par la mort de l'Ancien, il est réveillé pour la forme : n'appeler que les rôles encore actifs
                // dirait à la table lesquels sont chez les loups.
                var porteur = partie.JoueurAvecCarte(role.Id) ?? partie.PuniAvecPouvoir(role.Id);
                // Un Pouvoir déterré sert pendant le réveil du Fossoyeur : il n'est jamais appelé une seconde fois.
                if (role.Type == TypeCarte.Pouvoir && porteur?.AEncore(role.Id) == false) continue;
                bool puni = role.Type == TypeCarte.Pouvoir && porteur?.SansPouvoir == true;
                List<Joueur> joueurs = role.Id == IdsCartes.LoupGarou
                    ? partie.JoueursEnJeu.Where(j => j.EstLoup).ToList()
                    : role.Type == TypeCarte.Pouvoir ? (porteur == null ? new List<Joueur>() : new List<Joueur> { porteur })
                    : partie.JoueursEnJeu.Where(j => j.AEncore(role.Id)).ToList();
                if (joueurs.Count == 0) continue;
                if (role.Id == IdsCartes.InfectePereDesLoups && !InfectionPossible) continue;
                if (role.Id == IdsCartes.LoupBlanc && !NuitDuLoupBlanc) continue;
                if (role.Id == IdsCartes.Necromancien && partie.Joueurs.All(j => j.EstEnJeu)) continue;
                // Le pouvoir du Juge bègue sert le jour, comme celui du Chasseur : il montre son signe même s'il est bloqué.
                bool bloque = role.Type == TypeCarte.Pouvoir && role.Id != IdsCartes.JugeBegue && role.Id != IdsCartes.Fossoyeur && !puni && joueurs.Contains(CibleGourgandine);
                bool pourLaForme = puni || (role.Id == IdsCartes.Renard && partie.FlairPerdu && !RenardAFlaire)
                    || (role.Id == IdsCartes.Fossoyeur && porteur.PouvoirDeterre == null && partie.PouvoirsADeterrer.Count == 0)
                    || (role.Id == IdsCartes.LoupBlanc && CiblesDuLoupBlanc.Count == 0)
                    || (role.Id == IdsCartes.GrandMechantLoup && CiblesDuGrandMechantLoup.Count == 0);
                etapes.Add(new EtapeReveil(role, joueurs, bloque, pourLaForme));
            }
            return etapes;
        }

        // ------------------------------------------------------------------
        // Saisie des choix par le MJ

        Joueur DetenteurActif(string idCarte, string nomRole)
        {
            ExigerEnCours();
            var j = partie.JoueurAvecCarte(idCarte);
            if (j == null) throw new RegleException($"Plus aucun joueur n'a la carte {nomRole}.");
            if (CibleGourgandine == j) throw new RegleException($"{nomRole} est bloqué cette nuit : son pouvoir ne se déclenche pas.");
            return j;
        }

        void ExigerEnCours()
        {
            if (Terminee) throw new RegleException("Cette nuit est terminée.");
        }

        static void ExigerEnJeu(Joueur cible)
        {
            if (cible == null || !cible.EstEnJeu) throw new RegleException($"{cible} n'est plus en jeu.");
        }

        void ExigerPremiereNuit(string role)
        {
            if (!EstPremiereNuit) throw new RegleException($"{role} n'agit que la première nuit.");
        }

        public void CupidonLie(Joueur a, Joueur b)
        {
            ExigerPremiereNuit("Cupidon");
            DetenteurActif(IdsCartes.Cupidon, "Cupidon");
            ExigerEnJeu(a); ExigerEnJeu(b);
            if (a == b) throw new RegleException("Il faut deux amoureux différents.");
            partie.Amoureux1 = a;
            partie.Amoureux2 = b;
            partie.Noter($"Cupidon lie {a} et {b}.", CatalogueCartes.Cupidon);
        }

        public void VoleurEchange(DefinitionCarte carteHorsJeu)
        {
            ExigerPremiereNuit("Le Voleur");
            var voleur = DetenteurActif(IdsCartes.Voleur, "Voleur");
            partie.EchangerAvecHorsJeu(voleur, carteHorsJeu);
            partie.Noter($"{voleur} (Voleur) prend la carte {carteHorsJeu.Nom}.", CatalogueCartes.Voleur);
        }

        public void EnfantSauvageChoisitMentor(Joueur mentor)
        {
            ExigerPremiereNuit("L'Enfant sauvage");
            ExigerEnCours();
            var enfant = partie.JoueursEnJeu.FirstOrDefault(j => j.AEncore(IdsCartes.EnfantSauvage));
            if (enfant == null) throw new RegleException("Aucun Enfant sauvage en jeu.");
            ExigerEnJeu(mentor);
            if (mentor == enfant) throw new RegleException("L'Enfant sauvage doit choisir un autre joueur.");
            partie.EnfantSauvage = enfant;
            partie.Mentor = mentor;
            partie.Noter($"{enfant} (Enfant sauvage) choisit {mentor} comme mentor.", CatalogueCartes.EnfantSauvage);
        }

        public void GourgandineBloque(Joueur cible)
        {
            var g = DetenteurActif(IdsCartes.Gourgandine, "Gourgandine");
            ExigerEnJeu(cible);
            if (cible == g) throw new RegleException("La Gourgandine ne peut pas se choisir elle-même.");
            if (cible == partie.DerniereCibleGourgandine)
                throw new RegleException("La Gourgandine ne peut pas choisir la même personne deux nuits de suite.");
            CibleGourgandine = cible;
            partie.Noter($"{g} (Gourgandine) passe la nuit avec {cible} : son pouvoir est bloqué.", CatalogueCartes.Gourgandine);
        }

        /// <summary>
        /// La Voyante regarde une carte du joueur choisi. CBEA (rectification de Coline) :
        /// la carte Pouvoir tant qu'elle est cachée, la Race seulement si le Pouvoir est
        /// déjà perdu, quel que soit le numéro de la nuit. Classique : l'unique carte.
        /// </summary>
        public DefinitionCarte VoyanteRegarde(Joueur cible)
        {
            var v = DetenteurActif(IdsCartes.Voyante, "Voyante");
            ExigerEnJeu(cible);
            var carte = cible.ProchaineCarteAPerdre;
            partie.Noter($"{v} (Voyante) regarde {cible} : {carte.Definition.Nom}.", CatalogueCartes.Voyante);
            partie.visions.Add(new Vision(Numero, v, cible, carte.Definition));
            return carte.Definition;
        }

        public void LoupsChoisissent(Joueur victime)
        {
            ExigerEnCours();
            ExigerEnJeu(victime);
            if (!partie.JoueursEnJeu.Any(j => j.EstLoup)) throw new RegleException("Il n'y a plus de loup en jeu.");
            VictimeLoups = victime;
            partie.Noter($"Les loups choisissent {victime}.", CatalogueCartes.LoupGarou);
        }

        public void SalvateurProtege(Joueur cible)
        {
            var s = DetenteurActif(IdsCartes.Salvateur, "Salvateur");
            ExigerEnJeu(cible);
            if (cible == partie.DernierProtege)
                throw new RegleException("Le Salvateur ne peut pas protéger la même personne deux nuits de suite.");
            Protege = cible;
            partie.Noter($"{s} (Salvateur) protège {cible}.", CatalogueCartes.Salvateur);
        }

        /// <summary>Le Chien-loup choisit son camp, une fois pour toutes. Seul le MJ connaît son choix.</summary>
        public void ChienLoupChoisit(bool loup)
        {
            ExigerPremiereNuit("Le Chien-loup");
            ExigerEnCours();
            var chien = partie.JoueurAvecCarte(IdsCartes.ChienLoup);
            if (chien == null) throw new RegleException("Aucun Chien-loup en jeu.");
            chien.ChoisitLoup = loup;
            partie.Noter($"{chien} (Chien-loup) choisit d'être {(loup ? "un Loup-Garou" : "un simple villageois")}.", CatalogueCartes.ChienLoup);
        }

        /// <summary>
        /// L'infection remplace l'attaque des loups : il faut une victime, qui ne soit pas déjà un loup, et
        /// un Infecte père des loups qui n'a pas encore utilisé son pouvoir.
        /// </summary>
        public bool InfectionPossible =>
            !partie.InfectionUtilisee && VictimeLoups != null && !VictimeLoups.EstLoup
            && partie.JoueurAvecCarte(IdsCartes.InfectePereDesLoups) != null;

        public void InfecterLaVictime()
        {
            ExigerEnCours();
            if (!InfectionPossible) throw new RegleException("L'Infecte père des loups ne peut pas infecter cette nuit.");
            Infection = true;
            partie.Noter($"{partie.JoueurAvecCarte(IdsCartes.InfectePereDesLoups)} (Infecte père des loups) infecte {VictimeLoups}.",
                CatalogueCartes.InfectePereDesLoups);
        }

        /// <summary>
        /// Les cibles du second réveil : ni un loup, ni la victime des loups. Aucune dès qu'un autre loup est
        /// éliminé, c'est-à-dire sans plus aucune carte.
        /// </summary>
        public IReadOnlyList<Joueur> CiblesDuGrandMechantLoup => partie.SecondReveilPerdu ? new List<Joueur>()
            : partie.JoueursEnJeu.Where(j => !j.EstLoup && j != VictimeLoups).ToList();

        public void GrandMechantLoupAttaque(Joueur cible)
        {
            ExigerEnCours();
            var grand = partie.JoueurAvecCarte(IdsCartes.GrandMechantLoup);
            if (grand == null) throw new RegleException("Aucun Grand méchant loup en jeu.");
            if (partie.SecondReveilPerdu) throw new RegleException("Un autre loup est éliminé : le Grand méchant loup n'attaque plus seul.");
            ExigerEnJeu(cible);
            if (!CiblesDuGrandMechantLoup.Contains(cible))
                throw new RegleException("Le Grand méchant loup doit désigner une autre victime que celle des loups, et jamais un loup.");
            VictimeGrandMechantLoup = cible;
            partie.Noter($"{grand} (Grand méchant loup) attaque {cible}.", CatalogueCartes.GrandMechantLoup);
        }

        /// <summary>Le Loup blanc attaque une nuit sur deux, à partir de la 2e.</summary>
        public bool NuitDuLoupBlanc => Numero % 2 == 0;

        /// <summary>Les autres loups encore en jeu, seules cibles du Loup blanc.</summary>
        public IReadOnlyList<Joueur> CiblesDuLoupBlanc =>
            partie.JoueursEnJeu.Where(j => j.EstLoup && !j.AEncore(IdsCartes.LoupBlanc)).ToList();

        public void LoupBlancAttaque(Joueur cible)
        {
            ExigerEnCours();
            var blanc = partie.JoueurAvecCarte(IdsCartes.LoupBlanc);
            if (blanc == null) throw new RegleException("Aucun Loup blanc en jeu.");
            if (!NuitDuLoupBlanc) throw new RegleException("Le Loup blanc n'attaque qu'une nuit sur deux, à partir de la deuxième.");
            ExigerEnJeu(cible);
            if (!CiblesDuLoupBlanc.Contains(cible)) throw new RegleException("Le Loup blanc ne peut attaquer qu'un autre loup.");
            VictimeLoupBlanc = cible;
            partie.Noter($"{blanc} (Loup blanc) attaque {cible}.", CatalogueCartes.LoupBlanc);
        }

        /// <summary>
        /// Vrai s'il y a au moins un loup parmi le joueur désigné et ses deux voisins encore en jeu. Le Renard
        /// lui-même ne compte pas. S'il n'y a aucun loup, il perd son flair pour le reste de la partie.
        /// </summary>
        public bool RenardFlaire(Joueur cible)
        {
            var renard = DetenteurActif(IdsCartes.Renard, "Renard");
            if (partie.FlairPerdu) throw new RegleException("Le Renard a perdu son flair.");
            ExigerEnJeu(cible);
            bool loup = Voisins(cible).Append(cible).Any(j => j != renard && j.EstLoup);
            RenardAFlaire = true;
            if (!loup) partie.FlairPerdu = true;
            partie.flairs.Add(new Flair(Numero, renard, cible, loup));
            partie.Noter($"{renard} (Renard) flaire autour de {cible} : {(loup ? "au moins un loup" : "aucun loup, il perd son flair")}.", CatalogueCartes.Renard);
            return loup;
        }

        /// <summary>Le Fossoyeur reprend un Pouvoir perdu, tel quel, une fois pour toutes.</summary>
        public void FossoyeurDeterre(DefinitionCarte pouvoir)
        {
            var f = DetenteurActif(IdsCartes.Fossoyeur, "Fossoyeur");
            if (EstPremiereNuit) throw new RegleException("Le Fossoyeur agit à partir de la deuxième nuit.");
            if (f.PouvoirDeterre != null) throw new RegleException("Le Fossoyeur a déjà déterré un Pouvoir.");
            if (!partie.PouvoirsADeterrer.Contains(pouvoir)) throw new RegleException($"{pouvoir} ne peut pas être déterré.");
            f.PouvoirDeterre = pouvoir;
            partie.Noter($"{f} (Fossoyeur) déterre {pouvoir.Nom}.", CatalogueCartes.Fossoyeur);
        }

        /// <summary>Les victimes des loups, Grand méchant loup et Loup blanc compris : la Sorcière peut en sauver une.</summary>
        public IReadOnlyList<Joueur> VictimesASauver =>
            new[] { VictimeLoups, VictimeGrandMechantLoup, VictimeLoupBlanc }.Where(j => j != null).Distinct().ToList();

        /// <summary>Sauve cette victime (par défaut, celle des loups).</summary>
        public void SorciereUtilisePotionDeVie(Joueur victime = null)
        {
            var s = DetenteurActif(IdsCartes.Sorciere, "Sorcière");
            // Il agit avant les loups : il n'y a encore personne à sauver (règle de Coline).
            if (s.ADeterre(IdsCartes.Sorciere)) throw new RegleException("Le Fossoyeur ne peut utiliser que la potion de mort.");
            if (partie.PotionVieUtilisee) throw new RegleException("La potion de vie a déjà été utilisée.");
            if (VictimesASauver.Count == 0) throw new RegleException("Les loups n'ont désigné personne.");
            victime ??= VictimesASauver[0];
            if (!VictimesASauver.Contains(victime)) throw new RegleException($"{victime} n'est pas une victime des loups.");
            JoueurSauve = victime;
            partie.Noter($"{s} (Sorcière) sauve {victime}.", CatalogueCartes.Sorciere);
        }

        public void SorciereUtilisePotionDeMort(Joueur cible)
        {
            var s = DetenteurActif(IdsCartes.Sorciere, "Sorcière");
            if (partie.PotionMortUtilisee) throw new RegleException("La potion de mort a déjà été utilisée.");
            ExigerEnJeu(cible);
            CibleSorciere = cible;
            partie.Noter($"{s} (Sorcière) empoisonne {cible}.", CatalogueCartes.Sorciere);
        }

        public void CorbeauDesigne(Joueur cible)
        {
            var c = DetenteurActif(IdsCartes.Corbeau, "Corbeau");
            ExigerEnJeu(cible);
            CibleCorbeau = cible;
            partie.Noter($"{c} (Corbeau) désigne {cible}.", CatalogueCartes.Corbeau);
        }

        // ------------------------------------------------------------------
        // Aube

        bool Echappe(Joueur victime) => victime == JoueurSauve || victime == Protege;

        /// <summary>
        /// L'Ancien ne perd rien à sa première attaque des loups. Protégé ou sauvé, il garde sa résistance.
        /// Une tentative d'infection et l'attaque du Grand méchant loup comptent aussi. Null s'il ne résiste pas cette nuit.
        /// </summary>
        Joueur AncienQuiResiste => partie.AncienAResiste ? null
            : new[] { VictimeLoups, VictimeGrandMechantLoup }.FirstOrDefault(j => j != null && !Echappe(j) && j.AEncore(IdsCartes.Ancien));

        /// <summary>Les joueurs à qui une attaque de loup fait perdre une carte : une seule chacun, même attaqués deux fois.</summary>
        List<Joueur> TouchesParLesLoups()
        {
            var touches = new List<Joueur>();
            var ancien = AncienQuiResiste;
            if (VictimeLoups != null && !Infection && VictimeLoups != ancien && !Echappe(VictimeLoups)) touches.Add(VictimeLoups);
            if (VictimeGrandMechantLoup != null && VictimeGrandMechantLoup != ancien && !Echappe(VictimeGrandMechantLoup)
                && !touches.Contains(VictimeGrandMechantLoup)) touches.Add(VictimeGrandMechantLoup);
            if (VictimeLoupBlanc != null && !Echappe(VictimeLoupBlanc) && !touches.Contains(VictimeLoupBlanc)) touches.Add(VictimeLoupBlanc);
            return touches;
        }

        /// <summary>
        /// Calcule les pertes de la nuit sans les appliquer, pour que le MJ les vérifie.
        /// Une carte perdue par joueur, sauf en CBEA quand la Sorcière empoisonne la victime des loups :
        /// elle perd alors ses deux vies (règle de Coline). La protection annule l'attaque des loups et la
        /// potion de mort (pas le tir du Chasseur, qui a lieu le jour, ni la chaîne des amoureux).
        /// </summary>
        public ResultatAube CalculerAube()
        {
            ExigerEnCours();
            var attaques = TouchesParLesLoups();
            if (CibleSorciere != null && CibleSorciere != Protege)
            {
                attaques.Add(CibleSorciere);
                // L'Ancien meurt de la potion du premier coup, même s'il a encore ses deux cartes.
                while (CibleSorciere.AEncore(IdsCartes.Ancien) && attaques.Count(j => j == CibleSorciere) < CibleSorciere.CartesRestantes)
                    attaques.Add(CibleSorciere);
            }

            var resultat = new ResultatAube();
            // La potion de vie et la protection font échouer l'infection.
            resultat.AncienResiste = AncienQuiResiste;
            if (Infection && resultat.AncienResiste != VictimeLoups && !Echappe(VictimeLoups)) resultat.Infecte = VictimeLoups;
            resultat.PerdentUneCarte.AddRange(partie.Variante == Variante.CBEA ? attaques : attaques.Distinct());

            // L'épée rouillée s'ajoute aux attaques, même si le loup est protégé. S'il a été éliminé
            // entre-temps, personne ne le remplace.
            var blesse = partie.LoupBlesse;
            if (blesse != null && blesse.EstEnJeu && resultat.PerdentUneCarte.Count(j => j == blesse) < blesse.CartesRestantes)
                resultat.PerdentUneCarte.Add(blesse);
            return resultat;
        }

        /// <summary>
        /// Applique l'aube. Le MJ peut passer une liste corrigée à la main (un joueur deux fois : deux cartes) ;
        /// sinon on applique le calcul de <see cref="CalculerAube"/>.
        /// </summary>
        public ResultatAube ConfirmerAube(IEnumerable<Joueur> pertesCorrigees = null)
        {
            var resultat = CalculerAube();
            if (pertesCorrigees != null)
            {
                resultat.PerdentUneCarte.Clear();
                resultat.PerdentUneCarte.AddRange(pertesCorrigees);
            }

            if (SorciereSauve) partie.PotionVieUtilisee = true;
            if (CibleSorciere != null) partie.PotionMortUtilisee = true;
            partie.DernierProtege = Protege;
            partie.DerniereCibleGourgandine = CibleGourgandine;

            var touches = TouchesParLesLoups();
            if (resultat.AncienResiste != null)
            {
                partie.AncienAResiste = true;
                partie.Noter($"{resultat.AncienResiste} (Ancien) résiste à l'attaque des loups.", CatalogueCartes.Ancien);
            }

            // Le Chevalier ne se venge que si l'attaque des loups a réussi et que le MJ ne l'a pas retirée.
            var chevalier = partie.JoueurAvecCarte(IdsCartes.Chevalier);
            bool devore = chevalier != null && touches.Contains(chevalier) && resultat.PerdentUneCarte.Contains(chevalier);
            if (partie.LoupBlesse != null && resultat.PerdentUneCarte.Contains(partie.LoupBlesse))
                partie.Noter($"L'épée rouillée du Chevalier fait perdre une carte à {partie.LoupBlesse}.", CatalogueCartes.Chevalier);
            partie.LoupBlesse = null;

            // Les chaînes (amoureux) s'ajoutent aux pertes dues aux attaques.
            // Si la potion de mort prend sa dernière carte à l'Ancien, les pouvoirs s'éteignent. L'attaque des
            // loups passe d'abord : s'ils l'achèvent la même nuit, il n'y a pas de punition.
            int rangPotion = CibleSorciere == null || CibleSorciere == Protege ? -1 : touches.Contains(CibleSorciere) ? 2 : 1;
            int coups = 0;
            bool punition = false;
            foreach (var j in resultat.PerdentUneCarte)
            {
                if (j == CibleSorciere && ++coups >= rangPotion && Partie.VaPerdreSaCarteAncien(j)) punition = true;
                partie.PerdreUneCarte(j, "attaque de la nuit");
            }

            // Loup dès le réveil, s'il n'a pas été éliminé autrement cette nuit : il compte pour l'ours et la victoire.
            if (Infection) partie.InfectionUtilisee = true;
            if (resultat.Infecte != null && resultat.Infecte.EstEnJeu)
            {
                partie.VictimeInfectee = resultat.Infecte;
                resultat.Infecte.EstDevenuLoup = true;
                partie.Noter($"{resultat.Infecte} est infecté et devient Loup-Garou.");
            }
            else if (Infection) partie.Noter($"L'infection de {VictimeLoups} échoue.");
            // Après l'infection : loup dès ce réveil, l'infecté garde son Pouvoir.
            if (punition) partie.EteindreLesPouvoirs();

            if (devore)
            {
                partie.LoupBlesse = PremierLoupAGauche(chevalier);
                partie.Noter(partie.LoupBlesse == null ? "Le Chevalier est dévoré, mais il n'y a pas de loup à blesser."
                    : $"{chevalier} (Chevalier) blesse {partie.LoupBlesse}, qui perdra une carte au prochain réveil.", CatalogueCartes.Chevalier);
            }

            partie.MarqueCorbeau = CibleCorbeau;
            resultat.OursGrogne = CalculerOurs();
            if (resultat.OursGrogne) partie.Noter("L'ours grogne.", CatalogueCartes.MontreurOurs);

            Terminee = true;
            partie.TerminerNuit();
            partie.Noter("Le village se réveille.");
            return resultat;
        }

        /// <summary>
        /// L'ours grogne si un des deux voisins encore en jeu du Montreur est un loup.
        /// Calculé après les pertes de la nuit ; le Montreur doit avoir encore sa carte et ne pas être bloqué.
        /// </summary>
        bool CalculerOurs()
        {
            var montreur = partie.JoueurAvecCarte(IdsCartes.MontreurOurs);
            if (montreur == null || montreur == CibleGourgandine) return false;
            return Voisins(montreur).Any(v => v.EstLoup);
        }

        /// <summary>Les joueurs sont saisis dans le sens des aiguilles d'une montre : à gauche, c'est le suivant.</summary>
        Joueur PremierLoupAGauche(Joueur j) =>
            Enumerable.Range(1, partie.Joueurs.Count - 1)
                .Select(i => partie.Joueurs[(j.Place + i) % partie.Joueurs.Count])
                .FirstOrDefault(x => x.EstLoup);

        internal IEnumerable<Joueur> Voisins(Joueur j)
        {
            var cercle = partie.JoueursEnJeu.OrderBy(x => x.Place).ToList();
            if (cercle.Count < 2) yield break;
            int i = cercle.IndexOf(j);
            var droite = cercle[(i - 1 + cercle.Count) % cercle.Count];
            var gauche = cercle[(i + 1) % cercle.Count];
            yield return gauche;
            if (droite != gauche) yield return droite;
        }
    }
}
