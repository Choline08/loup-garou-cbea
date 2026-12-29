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
    }

    /// <summary>
    /// Cartes du PDF « LG (2) », avec l'ordre de réveil de la page « L'ordre de réveil ».
    /// Exception validée par Coline : le Voleur agit en tout premier la 1re nuit (avant Cupidon),
    /// pour pouvoir utiliser la carte volée dès cette nuit. Le Juge bègue, absent de cette page, passe en
    /// dernier la 1re nuit pour montrer son signe au MJ (demande de Coline). Ajoutés par Coline : le
    /// Chien-loup, qui choisit son camp avant le réveil des loups, et l'Infecte père des loups, juste après eux.
    /// </summary>
    public static class CatalogueCartes
    {
        static DefinitionCarte R(string id, string nom, Camp camp, int? n1, int? n2, string texte)
            => new DefinitionCarte(id, nom, TypeCarte.Race, camp, n1, n2, texte);

        static DefinitionCarte P(string id, string nom, int? n1, int? n2, string texte)
            => new DefinitionCarte(id, nom, TypeCarte.Pouvoir, Camp.Village, n1, n2, texte);

        public static readonly DefinitionCarte LoupGarou = R(IdsCartes.LoupGarou, "Loup-garou", Camp.Loups, 6, 3,
            "Chaque nuit, les Loups-Garous se réveillent ensemble et choisissent un joueur à éliminer.");
        public static readonly DefinitionCarte Villageois = R(IdsCartes.Villageois, "Villageois", Camp.Village, null, null,
            "N'a aucun pouvoir spécial « race ». Il participe aux discussions et aux votes.");
        public static readonly DefinitionCarte EnfantSauvage = R(IdsCartes.EnfantSauvage, "Enfant sauvage", Camp.Variable, 3, null,
            "Choisit un mentor au début. Si ce mentor perd ses deux cartes, il devient Loup-Garou.");
        public static readonly DefinitionCarte Soeur = R(IdsCartes.Soeur, "Sœur", Camp.Village, 11, 8,
            "Les deux sœurs se connaissent mutuellement. Ce sont des villageoises.");
        public static readonly DefinitionCarte Ange = R(IdsCartes.Ange, "Ange", Camp.Solitaire, null, null,
            "Gagne s'il est éliminé lors du premier vote du village. Sinon, il devient un simple villageois.");
        public static readonly DefinitionCarte ChienLoup = R(IdsCartes.ChienLoup, "Chien-loup", Camp.Variable, 2, null,
            "La 1re nuit, il choisit en secret d'être un simple villageois ou un Loup-Garou.");
        public static readonly DefinitionCarte VillageoisVillageois = R(IdsCartes.VillageoisVillageois, "Villageois-villageois", Camp.Village, null, null,
            "Sa carte est visible de tous dès le début : tout le monde sait qu'il est innocent.");
        public static readonly DefinitionCarte InfectePereDesLoups = R(IdsCartes.InfectePereDesLoups, "Infecte père des loups", Camp.Loups, 7, 4,
            "Un loup qui, une fois par partie, peut infecter la victime des loups au lieu de l'éliminer : elle devient Loup-Garou.");

        public static readonly DefinitionCarte Cupidon = P(IdsCartes.Cupidon, "Cupidon", 1, null,
            "Au début de la partie, il désigne deux amoureux.");
        public static readonly DefinitionCarte Voleur = P(IdsCartes.Voleur, "Voleur", 0, null,
            "Au début de la partie, il peut échanger sa carte Pouvoir avec une carte Pouvoir non distribuée.");
        public static readonly DefinitionCarte Gourgandine = P(IdsCartes.Gourgandine, "Gourgandine", 4, 1,
            "Choisit une personne qui ne pourra pas utiliser son pouvoir cette nuit.");
        public static readonly DefinitionCarte Voyante = P(IdsCartes.Voyante, "Voyante", 5, 2,
            "Chaque nuit, elle regarde une carte d'un joueur de son choix.");
        public static readonly DefinitionCarte Salvateur = P(IdsCartes.Salvateur, "Salvateur", 8, 5,
            "Chaque nuit, il protège un joueur, jamais le même deux nuits de suite.");
        public static readonly DefinitionCarte Sorciere = P(IdsCartes.Sorciere, "Sorcière", 9, 6,
            "Une potion de vie et une potion de mort, chacune utilisable une seule fois.");
        public static readonly DefinitionCarte Corbeau = P(IdsCartes.Corbeau, "Corbeau", 10, 7,
            "Chaque nuit, il désigne un joueur qui aura deux voix contre lui au vote du lendemain.");
        public static readonly DefinitionCarte MontreurOurs = P(IdsCartes.MontreurOurs, "Montreur d'ours", 12, 9,
            "Chaque matin, si un Loup-Garou est assis à côté de lui, l'ours grogne.");
        public static readonly DefinitionCarte Chasseur = P(IdsCartes.Chasseur, "Chasseur", null, null,
            "Lorsqu'il perd sa carte Chasseur, il désigne un joueur qui perd une carte.");
        public static readonly DefinitionCarte JugeBegue = P(IdsCartes.JugeBegue, "Juge bègue", 13, null,
            "La 1re nuit, il montre un signe au MJ. S'il le refait pendant un vote, il y en a un second, une seule fois.");
        public static readonly DefinitionCarte IdiotDuVillage = P(IdsCartes.IdiotDuVillage, "Idiot du village", null, null,
            "S'il est éliminé par vote, il ne perd pas de carte mais ne vote plus et ne peut plus être maire.");

        public static readonly DefinitionCarte Chevalier = P(IdsCartes.Chevalier, "Chevalier à l'épée rouillée", null, null,
            "Si les loups lui font perdre cette carte, le premier loup à sa gauche perd une carte au réveil suivant.");

        public static IReadOnlyList<DefinitionCarte> Toutes { get; } = new[]
        {
            LoupGarou, Villageois, EnfantSauvage, Soeur, Ange, ChienLoup, VillageoisVillageois, InfectePereDesLoups,
            Cupidon, Voleur, Gourgandine, Voyante, Salvateur, Sorciere, Corbeau, MontreurOurs,
            Chasseur, JugeBegue, IdiotDuVillage, Chevalier,
        };
    }
}
