using System.Collections.Generic;
using System.Linq;
using LoupGarou.Moteur;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.MJ
{
    /// <summary>
    /// Une sélection de cartes toute prête, en Version Double Cartes : une Race et un Pouvoir par joueur, sans carte en
    /// trop. Équilibrées avec un simulateur simplifié : loups et village gagnent à peu près aussi souvent.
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

        const string Simple = "Simple", Enquete = "Enquête", Surprises = "Surprises";
        const string TexteSimple = "Les rôles les plus connus, pour une première partie.";
        const string TexteEnquete = "Beaucoup d'indices à recouper sur la place des loups.";
        const string TexteSurprises = "L'Ange s'en mêle : attention au premier vote.";

        public static IReadOnlyList<PartiePrete> Toutes { get; } = new[]
        {
            new PartiePrete(5, Simple, TexteSimple, new[]
            {
                C.LoupGarou, C.EnfantSauvage, C.Villageois, C.Villageois, C.Villageois,
                C.Voyante, C.Sorciere, C.Chasseur, C.Corbeau, C.PetiteFille,
            }),
            new PartiePrete(5, Enquete, TexteEnquete, new[]
            {
                C.LoupGarou, C.ChienLoup, C.Soeur, C.Soeur, C.Villageois,
                C.Renard, C.MontreurOurs, C.Chevalier, C.PetiteFille, C.Gourgandine,
            }),
            new PartiePrete(5, Surprises, TexteSurprises, new[]
            {
                C.LoupGarou, C.ChienLoup, C.Ange, C.Villageois, C.Villageois,
                C.Cupidon, C.Sorciere, C.Voyante, C.Chasseur, C.JugeBegue,
            }),
            new PartiePrete(6, Simple, TexteSimple, new[]
            {
                C.LoupGarou, C.ChienLoup, C.Soeur, C.Soeur, C.Villageois, C.Villageois,
                C.Voyante, C.Sorciere, C.Chasseur, C.Salvateur, C.Corbeau, C.IdiotDuVillage,
            }),
            new PartiePrete(6, Enquete, TexteEnquete, new[]
            {
                C.GrandMechantLoup, C.EnfantSauvage, C.Ancien, C.VillageoisVillageois, C.Villageois, C.Villageois,
                C.Renard, C.MontreurOurs, C.Chevalier, C.PetiteFille, C.Gourgandine, C.Fossoyeur,
            }),
            new PartiePrete(6, Surprises, TexteSurprises, new[]
            {
                C.LoupGarou, C.ChienLoup, C.Ange, C.Villageois, C.Villageois, C.Villageois,
                C.Cupidon, C.Sorciere, C.Voyante, C.Chasseur, C.JugeBegue, C.Voleur,
            }, C.Salvateur, C.IdiotDuVillage),
            new PartiePrete(7, Simple, TexteSimple, new[]
            {
                C.LoupGarou, C.ChienLoup, C.EnfantSauvage, C.Soeur, C.Soeur, C.Villageois, C.Villageois,
                C.Voyante, C.Sorciere, C.Chasseur, C.Salvateur, C.Corbeau, C.IdiotDuVillage, C.Cupidon,
            }),
            new PartiePrete(7, Enquete, TexteEnquete, new[]
            {
                C.GrandMechantLoup, C.ChienLoup, C.EnfantSauvage, C.Ancien, C.VillageoisVillageois, C.Villageois, C.Villageois,
                C.Renard, C.MontreurOurs, C.Chevalier, C.PetiteFille, C.Gourgandine, C.Fossoyeur, C.Voyante,
            }),
            new PartiePrete(7, Surprises, TexteSurprises, new[]
            {
                C.InfectePereDesLoups, C.Ange, C.Soeur, C.Soeur, C.Villageois, C.Villageois, C.Villageois,
                C.Voyante, C.Sorciere, C.Chasseur, C.Salvateur, C.JugeBegue, C.Corbeau, C.Renard,
            }),
            new PartiePrete(8, Simple, TexteSimple, new[]
            {
                C.LoupGarou, C.LoupGarou, C.EnfantSauvage, C.Soeur, C.Soeur, C.Villageois, C.Villageois, C.Villageois,
                C.Voyante, C.Sorciere, C.Chasseur, C.Salvateur, C.Corbeau, C.IdiotDuVillage, C.Cupidon, C.PetiteFille,
            }),
            new PartiePrete(8, Enquete, TexteEnquete, new[]
            {
                C.GrandMechantLoup, C.ChienLoup, C.EnfantSauvage, C.Ancien, C.VillageoisVillageois, C.Villageois, C.Villageois, C.Villageois,
                C.Renard, C.MontreurOurs, C.Chevalier, C.PetiteFille, C.Gourgandine, C.Fossoyeur, C.Sorciere, C.Voyante,
            }),
            new PartiePrete(8, Surprises, TexteSurprises, new[]
            {
                C.InfectePereDesLoups, C.Ange, C.Ancien, C.Soeur, C.Soeur, C.Villageois, C.Villageois, C.Villageois,
                C.Voyante, C.Sorciere, C.Chasseur, C.Salvateur, C.JugeBegue, C.Corbeau, C.Renard, C.Cupidon,
            }),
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
