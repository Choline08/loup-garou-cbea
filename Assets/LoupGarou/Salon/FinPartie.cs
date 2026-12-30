using System.Collections.Generic;
using System.Linq;
using LoupGarou.MJ;
using LoupGarou.Moteur;

namespace LoupGarou.Salon
{
    /// <summary>Un joueur et toutes ses cartes, montrés à tous une fois la partie finie.</summary>
    public sealed class JoueurRevele
    {
        public string Pseudo { get; }

        /// <summary>La Race puis le Pouvoir, ou l'unique carte en variante classique.</summary>
        public IReadOnlyList<CarteJoueur> Cartes { get; }

        /// <summary>« devenu loup », « en couple avec Bruno »… ou vide.</summary>
        public string Mention { get; }

        public JoueurRevele(string pseudo, IEnumerable<CarteJoueur> cartes, string mention)
        {
            Pseudo = pseudo ?? "";
            Cartes = cartes.ToList();
            Mention = mention ?? "";
        }
    }

    /// <summary>
    /// La fin de la partie, le même message pour tous. C'est le seul moment où un joueur reçoit les cartes
    /// des autres, et seulement quand le MJ l'a décidé.
    /// </summary>
    public sealed class FinPartie
    {
        public string Vainqueur { get; }
        public IReadOnlyList<JoueurRevele> Joueurs { get; }

        public FinPartie(string vainqueur, IEnumerable<JoueurRevele> joueurs)
        {
            Vainqueur = vainqueur ?? "";
            Joueurs = joueurs.ToList();
        }

        /// <summary>Null tant que le MJ n'a pas choisi de montrer la fin.</summary>
        public static FinPartie Pour(PiloteMJ pilote)
        {
            if (pilote.Phase != Phase.Fin || !pilote.FinRevelee) return null;
            var partie = pilote.Partie;
            return new FinPartie(PiloteMJ.TexteVictoire(pilote.Vainqueur), partie.Joueurs.OrderBy(j => j.Place).Select(j =>
                new JoueurRevele(j.Pseudo,
                    // Sans le texte des cartes : à 18 joueurs, le message doit rester petit.
                    j.Cartes.OrderBy(c => c.Definition.Type).Select(c => CarteJoueur.De(c.Definition, partie.Variante, c.Perdue, avecTexte: false)),
                    Mention(partie, j))));
        }

        static string Mention(Partie partie, Joueur j)
        {
            var m = new List<string>();
            if (j.ChoisitLoup != null) m.Add(j.ChoisitLoup == true ? "a choisi les loups" : "a choisi le village");
            if (partie.VictimeInfectee == j) m.Add("infecté");
            else if (j.EstDevenuLoup) m.Add("devenu loup");
            if (j.PouvoirDeterre != null) m.Add($"a déterré {j.PouvoirDeterre.Nom}");
            var aime = partie.AmoureuxDe(j);
            if (aime != null) m.Add($"en couple avec {aime}");
            return string.Join(", ", m);
        }
    }
}
