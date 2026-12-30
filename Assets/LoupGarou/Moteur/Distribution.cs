using System;
using System.Collections.Generic;
using System.Linq;

namespace LoupGarou.Moteur
{
    /// <summary>Distribution aléatoire des cartes choisies par le MJ.</summary>
    public static class Distribution
    {
        /// <summary>
        /// CBEA : une Race et un Pouvoir par joueur. Il faut autant de Races que de joueurs ;
        /// les Pouvoirs en trop restent hors jeu. Les cartes mises de côté pour le Voleur ne sont
        /// jamais distribuées : elles rejoignent directement les cartes hors jeu.
        /// </summary>
        public static Partie CreerPartieCBEA(IList<string> pseudos, IList<DefinitionCarte> races,
            IList<DefinitionCarte> pouvoirs, OptionsPartie options, Random hasard,
            IEnumerable<DefinitionCarte> misesDeCote = null)
        {
            if (races.Any(c => c.Type != TypeCarte.Race) || pouvoirs.Any(c => c.Type != TypeCarte.Pouvoir))
                throw new RegleException("Les cartes Race et Pouvoir sont mélangées.");
            if (races.Count != pseudos.Count)
                throw new RegleException($"Il faut {pseudos.Count} cartes Race (une par joueur), pas {races.Count}.");
            if (pouvoirs.Count < pseudos.Count)
                throw new RegleException($"Il faut au moins {pseudos.Count} cartes Pouvoir.");

            var r = Melanger(races, hasard);
            var p = Melanger(pouvoirs, hasard);
            var attributions = pseudos.Select((nom, i) => new AttributionJoueur(nom, r[i], p[i]));
            return new Partie(Variante.CBEA, options, attributions, p.Skip(pseudos.Count).Concat(misesDeCote ?? Enumerable.Empty<DefinitionCarte>()));
        }

        /// <summary>Classique : une carte par joueur ; les cartes en trop et celles du Voleur restent hors jeu.</summary>
        public static Partie CreerPartieClassique(IList<string> pseudos, IList<DefinitionCarte> cartes,
            OptionsPartie options, Random hasard, IEnumerable<DefinitionCarte> misesDeCote = null)
        {
            if (cartes.Count < pseudos.Count)
                throw new RegleException($"Il faut au moins {pseudos.Count} cartes.");
            var c = Melanger(cartes, hasard);
            var attributions = pseudos.Select((nom, i) => new AttributionJoueur(nom, c[i]));
            return new Partie(Variante.Classique, options, attributions, c.Skip(pseudos.Count).Concat(misesDeCote ?? Enumerable.Empty<DefinitionCarte>()));
        }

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
