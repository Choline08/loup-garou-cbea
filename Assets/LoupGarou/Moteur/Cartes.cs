using System;
using System.Collections.Generic;

namespace LoupGarou.Moteur
{
    public enum Variante { Classique, CBEA }

    public enum TypeCarte { Race, Pouvoir }

    public enum Camp { Village, Loups, Solitaire, Variable }

    /// <summary>
    /// Description d'une carte, sans état de partie. Dans Unity, chaque
    /// ScriptableObject de carte produira une DefinitionCarte : ajouter une
    /// carte = ajouter des données, pas réécrire le moteur.
    /// </summary>
    public sealed class DefinitionCarte
    {
        public string Id { get; }
        public string Nom { get; }
        public TypeCarte Type { get; }
        public Camp Camp { get; }

        /// <summary>Rang dans l'ordre de réveil de la 1re nuit (null = ne se réveille pas).</summary>
        public int? OrdrePremiereNuit { get; }

        /// <summary>Rang dans l'ordre de réveil des nuits suivantes (null = ne se réveille pas).</summary>
        public int? OrdreNuitsSuivantes { get; }

        public string Texte { get; }

        public DefinitionCarte(string id, string nom, TypeCarte type, Camp camp,
            int? ordrePremiereNuit, int? ordreNuitsSuivantes, string texte)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Nom = nom;
            Type = type;
            Camp = camp;
            OrdrePremiereNuit = ordrePremiereNuit;
            OrdreNuitsSuivantes = ordreNuitsSuivantes;
            Texte = texte;
        }

        public override string ToString() => Nom;
    }

    /// <summary>Une carte posée devant un joueur, cachée ou retournée.</summary>
    public sealed class Carte
    {
        public DefinitionCarte Definition { get; internal set; }

        /// <summary>Une carte perdue est retournée face visible : tout le monde la voit.</summary>
        public bool Perdue { get; internal set; }

        public Carte(DefinitionCarte definition) { Definition = definition; }

        public override string ToString() => Definition.Nom + (Perdue ? " (perdue)" : "");
    }

    /// <summary>Identifiants des cartes connues du moteur.</summary>
    public static class IdsCartes
    {
        // Races
        public const string LoupGarou = "loup-garou";
        public const string Villageois = "villageois";
        public const string EnfantSauvage = "enfant-sauvage";
        public const string Soeur = "soeur";
        public const string Ange = "ange";
        public const string ChienLoup = "chien-loup";
        public const string VillageoisVillageois = "villageois-villageois";
        public const string InfectePereDesLoups = "infecte-pere-des-loups";
        public const string Ancien = "ancien";
        public const string LoupBlanc = "loup-blanc";
        public const string GrandMechantLoup = "grand-mechant-loup";

        // Pouvoirs
        public const string Chasseur = "chasseur";
        public const string Corbeau = "corbeau";
        public const string Cupidon = "cupidon";
        public const string JugeBegue = "juge-begue";
        public const string MontreurOurs = "montreur-ours";
        public const string Gourgandine = "gourgandine";
        public const string Salvateur = "salvateur";
        public const string Sorciere = "sorciere";
        public const string Voleur = "voleur";
        public const string Voyante = "voyante";
        public const string IdiotDuVillage = "idiot-du-village";
        public const string Chevalier = "chevalier";
        public const string Renard = "renard";
        public const string Fossoyeur = "fossoyeur";
        public const string PetiteFille = "petite-fille";
        public const string Necromancien = "necromancien";
    }

    /// <summary>
    /// Cartes du PDF « LG (2) », avec l'ordre de réveil de la page « L'ordre de réveil ».
    /// Exception validée par Coline : le Voleur agit en tout premier la 1re nuit (avant Cupidon),
    /// pour pouvoir utiliser la carte volée dès cette nuit. Le Juge bègue, absent de cette page, passe en
    /// dernier la 1re nuit pour montrer son signe au MJ (demande de Coline). Le Salvateur passe avant les loups, et non après
    /// eux comme dans le PDF (demande de Coline). Ajoutés par Coline : le
    /// Chien-loup, qui choisit son camp avant le réveil des loups, l'Infecte père des loups, juste après eux, puis
    /// le Grand méchant loup et le Loup blanc ; le Renard, après la Voyante ; le Fossoyeur, en tout premier à partir
    /// de la 2e nuit ; et le Nécromancien, en dernier.
    /// </summary>
    public static class CatalogueCartes
    {
        static DefinitionCarte R(string id, string nom, Camp camp, int? n1, int? n2, string texte)
            => new DefinitionCarte(id, nom, TypeCarte.Race, camp, n1, n2, texte);

        static DefinitionCarte P(string id, string nom, int? n1, int? n2, string texte)
            => new DefinitionCarte(id, nom, TypeCarte.Pouvoir, Camp.Village, n1, n2, texte);

        public static readonly DefinitionCarte LoupGarou = R(IdsCartes.LoupGarou, "Loup-garou", Camp.Loups, 8, 6,
            "Chaque nuit, les Loups-Garous se réveillent ensemble et choisissent un joueur à éliminer.");
        public static readonly DefinitionCarte Villageois = R(IdsCartes.Villageois, "Villageois", Camp.Village, null, null,
            "N'a aucun pouvoir spécial « race ». Il participe aux discussions et aux votes.");
        public static readonly DefinitionCarte EnfantSauvage = R(IdsCartes.EnfantSauvage, "Enfant sauvage", Camp.Variable, 3, null,
            "Choisit un mentor au début. Si ce mentor perd ses deux cartes, il devient Loup-Garou.");
        public static readonly DefinitionCarte Soeur = R(IdsCartes.Soeur, "Sœur", Camp.Village, 13, 12,
            "Les deux sœurs se connaissent mutuellement. Ce sont des villageoises.");
        public static readonly DefinitionCarte Ange = R(IdsCartes.Ange, "Ange", Camp.Solitaire, null, null,
            "Gagne s'il est éliminé lors du premier vote du village. Sinon, il devient un simple villageois.");
        public static readonly DefinitionCarte ChienLoup = R(IdsCartes.ChienLoup, "Chien-loup", Camp.Variable, 2, null,
            "La 1re nuit, il choisit en secret d'être un simple villageois ou un Loup-Garou.");
        public static readonly DefinitionCarte VillageoisVillageois = R(IdsCartes.VillageoisVillageois, "Villageois-villageois", Camp.Village, null, null,
            "Sa carte est visible de tous dès le début : tout le monde sait qu'il est innocent.");
        public static readonly DefinitionCarte InfectePereDesLoups = R(IdsCartes.InfectePereDesLoups, "Infecte père des loups", Camp.Loups, 9, 7,
            "Un loup qui, une fois par partie, peut infecter la victime des loups au lieu de l'éliminer : elle devient Loup-Garou.");

        public static readonly DefinitionCarte Ancien = R(IdsCartes.Ancien, "Ancien", Camp.Village, null, null,
            "Il résiste à la première attaque des loups. Si le village le tue, il meurt d'un coup et les villageois perdent leurs pouvoirs.");
        public static readonly DefinitionCarte LoupBlanc = R(IdsCartes.LoupBlanc, "Loup blanc", Camp.Solitaire, null, 9,
            "Il joue avec les loups mais doit finir seul en vie. Une nuit sur deux, il peut attaquer un autre loup.");

        public static readonly DefinitionCarte GrandMechantLoup = R(IdsCartes.GrandMechantLoup, "Grand méchant loup", Camp.Loups, 10, 8,
            "Il attaque avec les loups, puis se réveille seul pour une autre victime, tant qu'aucun autre loup n'est éliminé.");

        public static readonly DefinitionCarte Cupidon = P(IdsCartes.Cupidon, "Cupidon", 1, null,
            "Au début de la partie, il désigne deux amoureux.");
        public static readonly DefinitionCarte Voleur = P(IdsCartes.Voleur, "Voleur", 0, null,
            "Au début de la partie, il peut échanger sa carte Pouvoir avec une carte Pouvoir non distribuée.");
        public static readonly DefinitionCarte Gourgandine = P(IdsCartes.Gourgandine, "Gourgandine", 4, 2,
            "Choisit une personne qui ne pourra pas utiliser son pouvoir cette nuit.");
        public static readonly DefinitionCarte Voyante = P(IdsCartes.Voyante, "Voyante", 5, 3,
            "Chaque nuit, elle regarde une carte d'un joueur de son choix.");
        public static readonly DefinitionCarte Salvateur = P(IdsCartes.Salvateur, "Salvateur", 7, 5,
            "Chaque nuit, il protège un joueur, jamais le même deux nuits de suite.");
        public static readonly DefinitionCarte Sorciere = P(IdsCartes.Sorciere, "Sorcière", 11, 10,
            "Une potion de vie et une potion de mort, chacune utilisable une seule fois.");
        public static readonly DefinitionCarte Corbeau = P(IdsCartes.Corbeau, "Corbeau", 12, 11,
            "Chaque nuit, il désigne un joueur qui aura deux voix contre lui au vote du lendemain.");
        public static readonly DefinitionCarte MontreurOurs = P(IdsCartes.MontreurOurs, "Montreur d'ours", 14, 13,
            "Chaque matin, si un Loup-Garou est assis à côté de lui, l'ours grogne.");
        public static readonly DefinitionCarte Chasseur = P(IdsCartes.Chasseur, "Chasseur", null, null,
            "Lorsqu'il perd sa carte Chasseur, il désigne un joueur qui perd une carte.");
        public static readonly DefinitionCarte JugeBegue = P(IdsCartes.JugeBegue, "Juge bègue", 15, null,
            "La 1re nuit, il montre un signe au MJ. S'il le refait pendant un vote, il y en a un second, une seule fois.");
        public static readonly DefinitionCarte IdiotDuVillage = P(IdsCartes.IdiotDuVillage, "Idiot du village", null, null,
            "S'il est éliminé par vote, il ne perd pas de carte mais ne vote plus et ne peut plus être Capitaine.");

        public static readonly DefinitionCarte Chevalier = P(IdsCartes.Chevalier, "Chevalier à l'épée rouillée", null, null,
            "Si les loups lui font perdre cette carte, le premier loup à sa gauche perd une carte au réveil suivant.");
        public static readonly DefinitionCarte Renard = P(IdsCartes.Renard, "Renard", 6, 4,
            "La nuit, il désigne un joueur et apprend s'il y a un loup parmi lui et ses deux voisins. Sinon, il perd son flair.");
        public static readonly DefinitionCarte Fossoyeur = P(IdsCartes.Fossoyeur, "Fossoyeur", null, 1,
            "Une fois par partie, dès la 2e nuit, il déterre un Pouvoir perdu et le garde jusqu'à la fin.");

        public static readonly DefinitionCarte PetiteFille = P(IdsCartes.PetiteFille, "Petite fille", null, null,
            "La nuit, elle peut entrouvrir les yeux pendant le tour des loups, sans se faire surprendre.");
        public static readonly DefinitionCarte Necromancien = P(IdsCartes.Necromancien, "Nécromancien", null, 14,
            "La nuit, il peut parler avec les morts, qui lui répondent par des gestes.");

        /// <summary>
        /// Ordre d'affichage validé par Coline : par camp, puis des cartes les plus connues aux plus
        /// « niches ». Une nouvelle carte se place ici à la main.
        /// </summary>
        public static IReadOnlyList<DefinitionCarte> Toutes { get; } = new[]
        {
            // Village
            Villageois, Voyante, Sorciere, Chasseur, Cupidon, PetiteFille, Voleur, Salvateur, IdiotDuVillage, Ancien,
            Soeur, Corbeau, Renard, MontreurOurs, Chevalier, VillageoisVillageois, JugeBegue, Gourgandine, Fossoyeur, Necromancien,
            // Loups
            LoupGarou, GrandMechantLoup, InfectePereDesLoups,
            // Camp variable
            EnfantSauvage, ChienLoup,
            // Solitaires
            LoupBlanc, Ange,
        };

        /// <summary>La carte qui porte cet identifiant, pour relire une sauvegarde.</summary>
        public static DefinitionCarte ParId(string id)
        {
            foreach (var c in Toutes) if (c.Id == id) return c;
            throw new ArgumentException("Carte inconnue : " + id);
        }
    }
}
