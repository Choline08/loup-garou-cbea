using System.Collections.Generic;
using System.Linq;
using LoupGarou.Moteur;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.MJ
{
    /// <summary>
    /// Une sélection de cartes toute prête, en Version Double Cartes : une Race et un Pouvoir par joueur, sans carte en
    /// trop. Équilibrées avec un simulateur simplifié : l'équilibre est estimé, à ajuster après de vraies parties.
    /// </summary>
    public sealed class PartiePrete
    {
        public int Joueurs { get; }
        public string Nom { get; }
        public string Texte { get; }
        public IReadOnlyList<DefinitionCarte> Cartes { get; }
        public IReadOnlyList<DefinitionCarte> DeCote { get; }

        PartiePrete(int joueurs, string nom, string texte, DefinitionCarte[] cartes, params DefinitionCarte[] deCote)
        {
            Joueurs = joueurs;
            Nom = nom;
            Texte = texte;
            Cartes = cartes;
            DeCote = deCote;
        }

        const string Simple = "Simple", Enquete = "Enquête", Challenge = "Challenge";
        const string TexteSimple = "Les rôles les plus connus et les plus faciles à jouer.";
        const string TexteEnquete = "Quelques indices à recouper : le Voleur peut devenir Montreur d'ours ou Renard.";
        const string TexteChallenge = "Des rôles plus difficiles à jouer, et l'Ange à surveiller dès le premier vote.";

        /// <summary>Listes validées par Coline le 1er janvier 2027.</summary>
        public static IReadOnlyList<PartiePrete> Toutes { get; } = new[]
        {
            new PartiePrete(5, Simple, TexteSimple, new[]
            {
                C.LoupGarou, C.EnfantSauvage, C.Villageois, C.Villageois, C.Villageois,
                C.Voyante, C.Sorciere, C.Chasseur, C.PetiteFille, C.Salvateur,
            }),
            new PartiePrete(5, Enquete, TexteEnquete, new[]
            {
                C.LoupGarou, C.ChienLoup, C.Soeur, C.Soeur, C.Villageois,
                C.Voyante, C.Voleur, C.Chasseur, C.Corbeau, C.Gourgandine,
            }, C.MontreurOurs, C.Renard),
            new PartiePrete(5, Challenge, TexteChallenge, new[]
            {
                C.LoupGarou, C.EnfantSauvage, C.Ange, C.Ancien, C.Villageois,
                C.Cupidon, C.Gourgandine, C.JugeBegue, C.Corbeau, C.IdiotDuVillage,
            }),
            new PartiePrete(6, Simple, TexteSimple, new[]
            {
                C.LoupGarou, C.EnfantSauvage, C.Villageois, C.Villageois, C.Villageois, C.Villageois,
                C.Voyante, C.Sorciere, C.Chasseur, C.PetiteFille, C.Salvateur, C.Cupidon,
            }),
            new PartiePrete(6, Enquete, TexteEnquete, new[]
            {
                C.GrandMechantLoup, C.EnfantSauvage, C.Soeur, C.Soeur, C.Villageois, C.Villageois,
                C.Voyante, C.Voleur, C.Chasseur, C.Corbeau, C.Gourgandine, C.PetiteFille,
            }, C.MontreurOurs, C.Renard),
            new PartiePrete(6, Challenge, TexteChallenge, new[]
            {
                C.LoupGarou, C.EnfantSauvage, C.Ange, C.Ancien, C.Villageois, C.Villageois,
                C.Cupidon, C.Gourgandine, C.JugeBegue, C.Corbeau, C.IdiotDuVillage, C.Voleur,
            }, C.Sorciere, C.Salvateur),
            new PartiePrete(7, Simple, TexteSimple, new[]
            {
                C.LoupGarou, C.LoupGarou, C.Villageois, C.Villageois, C.Villageois, C.Villageois, C.Villageois,
                C.Voyante, C.Sorciere, C.Chasseur, C.PetiteFille, C.Salvateur, C.Cupidon, C.MontreurOurs,
            }),
            new PartiePrete(7, Enquete, TexteEnquete, new[]
            {
                C.GrandMechantLoup, C.ChienLoup, C.Soeur, C.Soeur, C.Villageois, C.Villageois, C.Villageois,
                C.Voyante, C.Voleur, C.Chasseur, C.Corbeau, C.Gourgandine, C.PetiteFille, C.Sorciere,
            }, C.MontreurOurs, C.Renard),
            new PartiePrete(7, Challenge, TexteChallenge, new[]
            {
                C.GrandMechantLoup, C.Ange, C.Ancien, C.Villageois, C.Villageois, C.Villageois, C.Villageois,
                C.Cupidon, C.Gourgandine, C.JugeBegue, C.Corbeau, C.IdiotDuVillage, C.Voleur, C.Fossoyeur,
            }, C.Sorciere, C.Salvateur),
            new PartiePrete(8, Simple, TexteSimple, new[]
            {
                C.LoupGarou, C.LoupGarou, C.EnfantSauvage, C.Villageois, C.Villageois, C.Villageois, C.Villageois, C.Villageois,
                C.Voyante, C.Sorciere, C.Chasseur, C.PetiteFille, C.Salvateur, C.Cupidon, C.MontreurOurs, C.Chevalier,
            }),
            new PartiePrete(8, Enquete, TexteEnquete, new[]
            {
                C.LoupGarou, C.GrandMechantLoup, C.Soeur, C.Soeur, C.VillageoisVillageois, C.Villageois, C.Villageois, C.Villageois,
                C.Voyante, C.Voleur, C.Chasseur, C.Corbeau, C.Gourgandine, C.PetiteFille, C.Sorciere, C.Fossoyeur,
            }, C.MontreurOurs, C.Renard),
            new PartiePrete(8, Challenge, TexteChallenge, new[]
            {
                C.InfectePereDesLoups, C.Ange, C.Ancien, C.Villageois, C.Villageois, C.Villageois, C.Villageois, C.Villageois,
                C.Cupidon, C.Gourgandine, C.JugeBegue, C.Corbeau, C.IdiotDuVillage, C.Voleur, C.Fossoyeur, C.Chevalier,
            }, C.Sorciere, C.Salvateur),
        };

        public static int JoueursMin => Toutes.Min(p => p.Joueurs);
        public static int JoueursMax => Toutes.Max(p => p.Joueurs);

        public static IReadOnlyList<PartiePrete> Pour(int joueurs) => Toutes.Where(p => p.Joueurs == joueurs).ToList();

        /// <summary>Remplace les cartes choisies par celles-ci. Les joueurs et les options ne changent pas.</summary>
        public void Choisir(PreparationPartie preparation)
        {
            preparation.Variante = Variante.CBEA;
            preparation.ReinitialiserCartes();
            foreach (var c in Cartes) preparation.ChangerQuantite(c, +1);
            foreach (var c in DeCote) preparation.MettreDeCote(c);
        }

        /// <summary>Faux dès que le MJ a changé une carte.</summary>
        public bool EstChoisie(PreparationPartie preparation) =>
            preparation.Variante == Variante.CBEA
            && preparation.NombreCartes == Cartes.Count && Cartes.GroupBy(c => c).All(g => preparation.Quantite(g.Key) == g.Count())
            && preparation.CartesDuVoleur.Count() == DeCote.Count && DeCote.All(c => preparation.QuantiteDeCote(c) == 1);
    }
}
