using System;
using System.Collections.Generic;
using System.Linq;
using LoupGarou.Moteur;

namespace LoupGarou.MJ
{
    /// <summary>
    /// Ce que le MJ règle avant de lancer la partie : variante, joueurs, cartes et options.
    /// Aucune composition n'est choisie d'office ; des parties toutes prêtes sont dans <see cref="PartiePrete"/>.
    /// </summary>
    public sealed class PreparationPartie
    {
        Variante variante = Variante.Classique;

        public Variante Variante
        {
            get => variante;
            set
            {
                variante = value;
                // En CBEA, le Voleur ne prend qu'un Pouvoir : les Races mises de côté n'ont plus lieu d'être.
                foreach (var c in misesDeCote.Select(m => m.carte).Where(c => !ConvientAuVoleur(c)).ToList()) RendreDuVoleur(c);
            }
        }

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

        /// <summary>Le maximum parmi les cartes principales : un exemplaire mis de côté pour le Voleur n'y est plus.</summary>
        public int MaximumRestant(DefinitionCarte carte) => Maximum(carte) - QuantiteDeCote(carte);

        public int Quantite(DefinitionCarte carte) => quantites.TryGetValue(carte, out var n) ? n : 0;

        public void ChangerQuantite(DefinitionCarte carte, int delta)
        {
            int n = Math.Max(0, Math.Min(MaximumRestant(carte), Quantite(carte) + delta));
            if (n == 0) quantites.Remove(carte);
            else quantites[carte] = n;
            // Sans Voleur, plus rien à mettre de côté.
            if (!AvecVoleur) foreach (var c in CartesDuVoleur.ToList()) RendreDuVoleur(c);
        }

        /// <summary>Remet toutes les cartes à 0, celles du Voleur comprises. Les joueurs et les options restent.</summary>
        public void ReinitialiserCartes()
        {
            misesDeCote.Clear();
            quantites.Clear();
        }

        static readonly (Camp camp, string titre)[] Camps =
        {
            (Camp.Village, "Village"), (Camp.Loups, "Loups"), (Camp.Variable, "Camp variable"), (Camp.Solitaire, "Solitaires"),
        };

        /// <summary>Les cartes à proposer, rangées par camp. Avec deux cartes par joueur, un Pouvoir n'a pas de camp : seules les Races y sont.</summary>
        public IEnumerable<(string titre, List<DefinitionCarte> cartes)> CartesParCamp() =>
            Camps.Select(c => (c.titre, CartesDisponibles
                .Where(x => x.Camp == c.camp && (Variante == Variante.Classique || x.Type == TypeCarte.Race)).ToList()))
                .Where(g => g.Item2.Count > 0);

        public List<DefinitionCarte> Pouvoirs => CartesDisponibles.Where(c => c.Type == TypeCarte.Pouvoir).ToList();

        IEnumerable<DefinitionCarte> CartesChoisies(Func<DefinitionCarte, bool> filtre) =>
            CartesDisponibles.Where(filtre).SelectMany(c => Enumerable.Repeat(c, Quantite(c)));

        public int NombreRaces => CartesChoisies(c => c.Type == TypeCarte.Race).Count();
        public int NombrePouvoirs => CartesChoisies(c => c.Type == TypeCarte.Pouvoir).Count();
        public int NombreCartes => NombreRaces + NombrePouvoirs;

        // ------------------------------------------------------------------
        // Cartes du Voleur : le MJ en met 2 de côté. Elles ne sont pas distribuées et ne comptent pas
        // dans les cartes à atteindre.

        public const int NombreCartesDuVoleur = 2;

        // « prise » : la carte vient des cartes principales, et y retourne si le MJ change d'avis.
        readonly List<(DefinitionCarte carte, bool prise)> misesDeCote = new List<(DefinitionCarte carte, bool prise)>();

        public bool AvecVoleur => Quantite(CatalogueCartes.Voleur) > 0;

        public IEnumerable<DefinitionCarte> CartesDuVoleur => misesDeCote.Select(m => m.carte);

        public int QuantiteDeCote(DefinitionCarte carte) => misesDeCote.Count(m => m.carte == carte);

        /// <summary>En CBEA, le Voleur échange son Pouvoir contre un autre Pouvoir. En classique, toute carte convient.</summary>
        public bool ConvientAuVoleur(DefinitionCarte carte) =>
            carte.Id != IdsCartes.Voleur && (Variante == Variante.Classique || carte.Type == TypeCarte.Pouvoir);

        public bool PeutMettreDeCote(DefinitionCarte carte) =>
            AvecVoleur && misesDeCote.Count < NombreCartesDuVoleur && ConvientAuVoleur(carte)
            && (Quantite(carte) > 0 || MaximumRestant(carte) > 0);

        /// <summary>Met une carte de côté pour le Voleur ; si elle était choisie, elle quitte les cartes principales.</summary>
        public void MettreDeCote(DefinitionCarte carte)
        {
            if (!PeutMettreDeCote(carte)) return;
            bool prise = Quantite(carte) > 0;
            if (prise) ChangerQuantite(carte, -1);
            misesDeCote.Add((carte, prise));
        }

        public void RendreDuVoleur(DefinitionCarte carte)
        {
            int i = misesDeCote.FindLastIndex(m => m.carte == carte);
            if (i < 0) return;
            bool prise = misesDeCote[i].prise;
            misesDeCote.RemoveAt(i);
            if (prise) quantites[carte] = Quantite(carte) + 1;
        }

        /// <summary>Les cartes choisies, en une ligne de texte, pour la sauvegarde : « carte=2 » ou « *carte » mise de côté.</summary>
        public string EcrireCartes() => string.Join(";", quantites.Select(q => q.Key.Id + "=" + q.Value)
            .Concat(misesDeCote.Select(m => (m.prise ? "*" : "+") + m.carte.Id)));

        public void RelireCartes(string cartes)
        {
            ReinitialiserCartes();
            foreach (var c in cartes.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int egal = c.IndexOf('=');
                if (egal > 0) quantites[CatalogueCartes.ParId(c.Substring(0, egal))] = int.Parse(c.Substring(egal + 1));
                else misesDeCote.Add((CatalogueCartes.ParId(c.Substring(1)), c[0] == '*'));
            }
        }

        // ------------------------------------------------------------------
        // Vérifications

        /// <summary>Ce qui empêche de lancer la partie. Liste vide = on peut lancer.</summary>
        public List<string> Problemes()
        {
            var p = new List<string>();
            int n = Pseudos.Count;
            if (n < Partie.JoueursMin(Variante) || n > Partie.JoueursMax)
                p.Add($"Il faut entre {Partie.JoueursMin(Variante)} et {Partie.JoueursMax} joueurs (actuellement {n}).");

            var doublons = Pseudos.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1);
            foreach (var d in doublons) p.Add($"Le pseudo « {d.Key} » est utilisé plusieurs fois.");

            // Le Chien-loup ne suffit pas : il peut choisir le village.
            if (!CartesChoisies(Distribution.EstLoupAssure).Any())
                p.Add("Il faut au moins une carte Loup-garou, Grand méchant loup ou Infecte père des loups.");

            if (Variante == Variante.CBEA)
            {
                if (NombreRaces < n) p.Add($"Il faut au moins {n} cartes Race, actuellement {NombreRaces}.");
                if (NombrePouvoirs < n) p.Add($"Il faut au moins {n} cartes Pouvoir, actuellement {NombrePouvoirs}.");
            }
            else if (NombreCartes < n)
            {
                p.Add($"Il faut au moins {n} cartes, actuellement {NombreCartes}.");
            }

            if (AvecVoleur && misesDeCote.Count < NombreCartesDuVoleur)
                p.Add($"Choisis les {NombreCartesDuVoleur} cartes à mettre de côté pour le Voleur (actuellement {misesDeCote.Count}).");
            return p;
        }

        /// <summary>Ce que devient chaque carte en trop : tirage au hasard à la distribution, sans compter celles du Voleur.</summary>
        public static string TexteDuTirage(int choisies, int joueurs) => choisies <= joueurs ? null
            : $"{joueurs} seront tirées au hasard, les autres écartées.";

        /// <summary>Demande de Coline : l'Infecte se joue sans autre carte de loup. On prévient, sans bloquer.</summary>
        public string AvertissementInfecte =>
            Quantite(CatalogueCartes.InfectePereDesLoups) > 0
            && Quantite(CatalogueCartes.LoupGarou) + Quantite(CatalogueCartes.ChienLoup) + Quantite(CatalogueCartes.GrandMechantLoup) > 0
                ? "avec l'Infecte père des loups, il ne devrait y avoir ni Loup-garou, ni Grand méchant loup, ni Chien-loup." : null;

        /// <summary>Validé par Coline : le Loup blanc est conseillé à 9 joueurs ou plus, avec deux autres loups. On prévient, sans bloquer.</summary>
        public string AvertissementLoupBlanc =>
            Quantite(CatalogueCartes.LoupBlanc) > 0
            && (Pseudos.Count < 9 || Quantite(CatalogueCartes.LoupGarou) + Quantite(CatalogueCartes.InfectePereDesLoups) + Quantite(CatalogueCartes.GrandMechantLoup) < 2)
                ? "le Loup blanc se joue plutôt à 9 joueurs ou plus, avec au moins deux autres loups." : null;

        /// <summary>Points à vérifier, qui n'empêchent pas de lancer la partie.</summary>
        public List<string> Avertissements()
        {
            var a = new List<string>();
            if (AvertissementInfecte != null) a.Add(AvertissementInfecte);
            if (AvertissementLoupBlanc != null) a.Add(AvertissementLoupBlanc);
            if (Quantite(CatalogueCartes.Soeur) == 1 && QuantiteDeCote(CatalogueCartes.Soeur) == 0) a.Add("Une seule carte Sœur : elle n'aura personne à reconnaître.");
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
                    CopierOptions(), hasard, CartesDuVoleur);

            return Distribution.CreerPartieClassique(Pseudos, CartesChoisies(c => true).ToList(), CopierOptions(), hasard, CartesDuVoleur);
        }

        OptionsPartie CopierOptions() => new OptionsPartie
        {
            ModeVote = Options.ModeVote,
            AbstentionPermise = Options.AbstentionPermise,
            VoixVisibles = Options.VoixVisibles,
        };
    }
}
