using System;
using System.Collections.Generic;
using System.Linq;
using LoupGarou.Moteur;

namespace LoupGarou.MJ
{
    /// <summary>
    /// Ce que le MJ règle avant de lancer la partie : variante, joueurs, cartes et options.
    /// Aucune composition n'est proposée d'office : le MJ choisit lui-même ses cartes.
    /// </summary>
    public sealed class PreparationPartie
    {
        public Variante Variante { get; set; } = Variante.CBEA;
        public OptionsPartie Options { get; set; } = new OptionsPartie();

        /// <summary>Pseudos dans l'ordre où les joueurs sont assis, dans le sens des aiguilles d'une montre (Montreur d'ours, Chevalier).</summary>
        public List<string> Pseudos { get; } = new List<string>();

        readonly Dictionary<DefinitionCarte, int> quantites = new Dictionary<DefinitionCarte, int>();

        /// <summary>Cartes que le MJ peut choisir.</summary>
        public IReadOnlyList<DefinitionCarte> CartesDisponibles { get; }

        public PreparationPartie(IReadOnlyList<DefinitionCarte> cartesDisponibles = null)
        {
            CartesDisponibles = cartesDisponibles ?? CatalogueCartes.Toutes;
        }

        // ------------------------------------------------------------------
        // Joueurs

        public void AjouterJoueur(string pseudo)
        {
            pseudo = (pseudo ?? "").Trim();
            if (pseudo.Length == 0) return;
            Pseudos.Add(pseudo);
        }

        public void RetirerJoueur(int index)
        {
            if (index >= 0 && index < Pseudos.Count) Pseudos.RemoveAt(index);
        }

        /// <summary>Déplace un joueur d'une place autour du cercle (−1 = vers le haut).</summary>
        public void DeplacerJoueur(int index, int sens)
        {
            int cible = index + sens;
            if (index < 0 || index >= Pseudos.Count || cible < 0 || cible >= Pseudos.Count) return;
            (Pseudos[index], Pseudos[cible]) = (Pseudos[cible], Pseudos[index]);
        }

        // ------------------------------------------------------------------
        // Cartes

        /// <summary>
        /// Nombre maximum d'exemplaires d'une carte : Loup-garou et Villageois autant que
        /// voulu, 2 Sœurs, et un seul exemplaire de chaque autre carte.
        /// </summary>
        public static int Maximum(DefinitionCarte carte)
        {
            if (carte.Id == IdsCartes.LoupGarou || carte.Id == IdsCartes.Villageois) return Partie.JoueursMax;
            if (carte.Id == IdsCartes.Soeur) return 2;
            return 1;
        }

        public int Quantite(DefinitionCarte carte) => quantites.TryGetValue(carte, out var n) ? n : 0;

        public void ChangerQuantite(DefinitionCarte carte, int delta)
        {
            int n = Math.Max(0, Math.Min(Maximum(carte), Quantite(carte) + delta));
            if (n == 0) quantites.Remove(carte);
            else quantites[carte] = n;
        }

        IEnumerable<DefinitionCarte> CartesChoisies(Func<DefinitionCarte, bool> filtre) =>
            CartesDisponibles.Where(filtre).SelectMany(c => Enumerable.Repeat(c, Quantite(c)));

        public int NombreRaces => CartesChoisies(c => c.Type == TypeCarte.Race).Count();
        public int NombrePouvoirs => CartesChoisies(c => c.Type == TypeCarte.Pouvoir).Count();
        public int NombreCartes => NombreRaces + NombrePouvoirs;

        // ------------------------------------------------------------------
        // Vérifications

        /// <summary>Ce qui empêche de lancer la partie. Liste vide = on peut lancer.</summary>
        public List<string> Problemes()
        {
            var p = new List<string>();
            int n = Pseudos.Count;
            if (n < Partie.JoueursMin || n > Partie.JoueursMax)
                p.Add($"Il faut entre {Partie.JoueursMin} et {Partie.JoueursMax} joueurs (actuellement {n}).");

            var doublons = Pseudos.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1);
            foreach (var d in doublons) p.Add($"Le pseudo « {d.Key} » est utilisé plusieurs fois.");

            // Le Chien-loup ne suffit pas : il peut choisir le village.
            if (Quantite(CatalogueCartes.LoupGarou) + Quantite(CatalogueCartes.InfectePereDesLoups) == 0)
                p.Add("Il faut au moins une carte Loup-garou ou Infecte père des loups.");

            if (Variante == Variante.CBEA)
            {
                if (NombreRaces != n) p.Add($"Il faut exactement {n} cartes Race (une par joueur), actuellement {NombreRaces}.");
                if (NombrePouvoirs < n) p.Add($"Il faut au moins {n} cartes Pouvoir, actuellement {NombrePouvoirs}.");
            }
            else if (NombreCartes < n)
            {
                p.Add($"Il faut au moins {n} cartes, actuellement {NombreCartes}.");
            }
            return p;
        }

        /// <summary>Demande de Coline : l'Infecte se joue sans autre carte de loup. On prévient, sans bloquer.</summary>
        public string AvertissementInfecte =>
            Quantite(CatalogueCartes.InfectePereDesLoups) > 0
            && Quantite(CatalogueCartes.LoupGarou) + Quantite(CatalogueCartes.ChienLoup) > 0
                ? "avec l'Infecte père des loups, il ne devrait y avoir ni Loup-garou ni Chien-loup." : null;

        /// <summary>Validé par Coline : le Loup blanc est conseillé à 9 joueurs ou plus, avec deux autres loups. On prévient, sans bloquer.</summary>
        public string AvertissementLoupBlanc =>
            Quantite(CatalogueCartes.LoupBlanc) > 0
            && (Pseudos.Count < 9 || Quantite(CatalogueCartes.LoupGarou) + Quantite(CatalogueCartes.InfectePereDesLoups) < 2)
                ? "le Loup blanc se joue plutôt à 9 joueurs ou plus, avec au moins deux autres loups." : null;

        /// <summary>Points à vérifier, qui n'empêchent pas de lancer la partie.</summary>
        public List<string> Avertissements()
        {
            var a = new List<string>();
            if (AvertissementInfecte != null) a.Add(AvertissementInfecte);
            if (AvertissementLoupBlanc != null) a.Add(AvertissementLoupBlanc);
            if (Quantite(CatalogueCartes.Soeur) == 1) a.Add("Une seule carte Sœur : elle n'aura personne à reconnaître.");
            if (Variante == Variante.Classique && NombreCartes > Pseudos.Count && Quantite(CatalogueCartes.Voleur) == 0)
                a.Add("Des cartes resteront hors jeu sans Voleur pour les utiliser.");
            return a;
        }

        public bool PeutLancer => Problemes().Count == 0;

        /// <summary>Distribue les cartes au hasard et crée la partie.</summary>
        public Partie Creer(Random hasard)
        {
            var problemes = Problemes();
            if (problemes.Count > 0) throw new RegleException(string.Join("\n", problemes));

            if (Variante == Variante.CBEA)
                return Distribution.CreerPartieCBEA(Pseudos,
                    CartesChoisies(c => c.Type == TypeCarte.Race).ToList(),
                    CartesChoisies(c => c.Type == TypeCarte.Pouvoir).ToList(),
                    CopierOptions(), hasard);

            return Distribution.CreerPartieClassique(Pseudos, CartesChoisies(c => true).ToList(), CopierOptions(), hasard);
        }

        OptionsPartie CopierOptions() => new OptionsPartie
        {
            ModeVote = Options.ModeVote,
            ModeEgalite = Options.ModeEgalite,
            AbstentionPermise = Options.AbstentionPermise,
            VoixVisibles = Options.VoixVisibles,
        };
    }
}
