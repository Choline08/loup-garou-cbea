using System;
using System.Collections.Generic;
using System.Linq;

namespace LoupGarou.Moteur
{
    /// <summary>Distribution aléatoire des cartes choisies par le MJ.</summary>
    public static class Distribution
    {
        /// <summary>
        /// CBEA : une Race et un Pouvoir par joueur, tirés au hasard s'il y en a trop, avec toujours au moins un
        /// loup. Les cartes non tirées sont écartées. Celles mises de côté pour le Voleur ne sont jamais
        /// distribuées : elles sont hors jeu, au choix du Voleur.
        /// </summary>
        public static Partie CreerPartieCBEA(IList<string> pseudos, IList<DefinitionCarte> races,
            IList<DefinitionCarte> pouvoirs, OptionsPartie options, Random hasard,
            IEnumerable<DefinitionCarte> misesDeCote = null)
        {
            int n = pseudos.Count;
            if (races.Any(c => c.Type != TypeCarte.Race) || pouvoirs.Any(c => c.Type != TypeCarte.Pouvoir))
                throw new RegleException("Les cartes Race et Pouvoir sont mélangées.");
            if (races.Count < n) throw new RegleException($"Il faut au moins {n} cartes Race.");
            if (pouvoirs.Count < n) throw new RegleException($"Il faut au moins {n} cartes Pouvoir.");

            var r = Tirer(races, n, hasard);
            var p = Melanger(pouvoirs, hasard);
            var attributions = pseudos.Select((nom, i) => new AttributionJoueur(nom, r[i], p[i]));
            return new Partie(Variante.CBEA, options, attributions, misesDeCote, r.Skip(n).Concat(p.Skip(n)));
        }

        /// <summary>Classique : une carte par joueur, tirée de la même façon.</summary>
        public static Partie CreerPartieClassique(IList<string> pseudos, IList<DefinitionCarte> cartes,
            OptionsPartie options, Random hasard, IEnumerable<DefinitionCarte> misesDeCote = null)
        {
            int n = pseudos.Count;
            if (cartes.Count < n) throw new RegleException($"Il faut au moins {n} cartes.");
            var c = Tirer(cartes, n, hasard);
            var attributions = pseudos.Select((nom, i) => new AttributionJoueur(nom, c[i]));
            return new Partie(Variante.Classique, options, attributions, misesDeCote, c.Skip(n));
        }

        /// <summary>
        /// Une carte qui garantit un loup dès le début. Pas le Chien-loup, qui peut choisir le village, ni le Loup
        /// blanc, qui joue pour lui seul.
        /// </summary>
        public static bool EstLoupAssure(DefinitionCarte c) =>
            c.Id == IdsCartes.LoupGarou || c.Id == IdsCartes.InfectePereDesLoups || c.Id == IdsCartes.GrandMechantLoup;

        /// <summary>Mélange les cartes ; les <paramref name="n"/> premières sont distribuées, avec au moins un loup si possible.</summary>
        static List<DefinitionCarte> Tirer(IList<DefinitionCarte> cartes, int n, Random hasard)
        {
            var c = Melanger(cartes, hasard);
            if (!c.Take(n).Any(EstLoupAssure))
            {
                int loup = c.FindIndex(EstLoupAssure);
                if (loup >= 0) Echanger(c, hasard.Next(n), loup);
            }
            // Une sœur seule n'aurait personne à reconnaître : si l'autre est écartée, elle l'est aussi.
            int soeur = c.FindIndex(0, n, x => x.Id == IdsCartes.Soeur);
            if (c.Count(x => x.Id == IdsCartes.Soeur) == 2 && c.Take(n).Count(x => x.Id == IdsCartes.Soeur) == 1)
            {
                var autres = Enumerable.Range(n, c.Count - n).Where(i => c[i].Id != IdsCartes.Soeur).ToList();
                if (autres.Count > 0) Echanger(c, soeur, autres[hasard.Next(autres.Count)]);
            }
            return c;
        }

        static void Echanger(List<DefinitionCarte> c, int i, int k) => (c[i], c[k]) = (c[k], c[i]);

        static List<T> Melanger<T>(IList<T> source, Random hasard)
        {
            var liste = source.ToList();
            for (int i = liste.Count - 1; i > 0; i--)
            {
                int k = hasard.Next(i + 1);
                (liste[i], liste[k]) = (liste[k], liste[i]);
            }
            return liste;
        }
    }
}
