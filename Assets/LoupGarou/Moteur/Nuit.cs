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

        public EtapeReveil(DefinitionCarte role, IReadOnlyList<Joueur> joueurs, bool bloque)
        {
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
        public bool SorciereSauve { get; private set; }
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
            var definitions = partie.Joueurs.SelectMany(j => j.Cartes).Select(c => c.Definition).Distinct();
            var ordonnees = definitions
                .Select(d => new { d, rang = EstPremiereNuit ? d.OrdrePremiereNuit : d.OrdreNuitsSuivantes })
                .Where(x => x.rang.HasValue)
                .OrderBy(x => x.rang.Value)
                .Select(x => x.d);

            foreach (var role in ordonnees)
            {
                List<Joueur> joueurs = role.Id == IdsCartes.LoupGarou
                    ? partie.JoueursEnJeu.Where(j => j.EstLoup).ToList()
                    : partie.JoueursEnJeu.Where(j => j.AEncore(role.Id)).ToList();
                if (joueurs.Count == 0) continue;
                // Le pouvoir du Juge bègue sert le jour, comme celui du Chasseur : il montre son signe même s'il est bloqué.
                bool bloque = role.Type == TypeCarte.Pouvoir && role.Id != IdsCartes.JugeBegue && joueurs.Contains(CibleGourgandine);
                etapes.Add(new EtapeReveil(role, joueurs, bloque));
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

        public void SorciereUtilisePotionDeVie()
        {
            var s = DetenteurActif(IdsCartes.Sorciere, "Sorcière");
            if (partie.PotionVieUtilisee) throw new RegleException("La potion de vie a déjà été utilisée.");
            if (VictimeLoups == null) throw new RegleException("Les loups n'ont désigné personne.");
            SorciereSauve = true;
            partie.Noter($"{s} (Sorcière) sauve {VictimeLoups}.", CatalogueCartes.Sorciere);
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

        /// <summary>
        /// Calcule les pertes de la nuit sans les appliquer, pour que le MJ les vérifie.
        /// Une carte perdue par joueur, sauf en CBEA quand la Sorcière empoisonne la victime des loups :
        /// elle perd alors ses deux vies (règle de Coline). La protection annule l'attaque des loups et la
        /// potion de mort (pas le tir du Chasseur, qui a lieu le jour, ni la chaîne des amoureux).
        /// </summary>
        public ResultatAube CalculerAube()
        {
            ExigerEnCours();
            var attaques = new List<Joueur>();
            if (VictimeLoups != null && !SorciereSauve) attaques.Add(VictimeLoups);
            if (CibleSorciere != null) attaques.Add(CibleSorciere);

            var resultat = new ResultatAube();
            foreach (var j in partie.Variante == Variante.CBEA ? attaques : attaques.Distinct())
                if (j != Protege) resultat.PerdentUneCarte.Add(j);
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

            // Les chaînes (amoureux) s'ajoutent aux pertes dues aux attaques.
            foreach (var j in resultat.PerdentUneCarte)
                partie.PerdreUneCarte(j, "attaque de la nuit");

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

        internal IEnumerable<Joueur> Voisins(Joueur j)
        {
            var cercle = partie.JoueursEnJeu.OrderBy(x => x.Place).ToList();
            if (cercle.Count < 2) yield break;
            int i = cercle.IndexOf(j);
            var gauche = cercle[(i - 1 + cercle.Count) % cercle.Count];
            var droite = cercle[(i + 1) % cercle.Count];
            yield return gauche;
            if (droite != gauche) yield return droite;
        }
    }
}
