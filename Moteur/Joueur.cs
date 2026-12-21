using System.Collections.Generic;
using System.Linq;

namespace LoupGarou.Moteur
{
    public sealed class Joueur
    {
        public int Id { get; }
        public string Pseudo { get; }

        /// <summary>Place autour du cercle (0, 1, 2…), utilisée par le Montreur d'ours.</summary>
        public int Place { get; }

        /// <summary>
        /// Cartes dans l'ordre où elles se perdent. CBEA : [Pouvoir, Race].
        /// Classique : une seule carte.
        /// </summary>
        public IReadOnlyList<Carte> Cartes => cartes;
        readonly List<Carte> cartes;

        /// <summary>Faux après un vote contre l'Idiot du village.</summary>
        public bool PeutVoter { get; internal set; } = true;

        /// <summary>Faux après un vote contre l'Idiot du village.</summary>
        public bool PeutEtreMaire { get; internal set; } = true;

        /// <summary>Vrai quand l'Enfant sauvage est devenu loup.</summary>
        public bool EstDevenuLoup { get; internal set; }

        internal Joueur(int id, string pseudo, int place, List<Carte> cartes)
        {
            Id = id;
            Pseudo = pseudo;
            Place = place;
            this.cartes = cartes;
        }

        public Carte Race => cartes.FirstOrDefault(c => c.Definition.Type == TypeCarte.Race);
        public Carte Pouvoir => cartes.FirstOrDefault(c => c.Definition.Type == TypeCarte.Pouvoir);

        public int CartesRestantes => cartes.Count(c => !c.Perdue);
        public bool EstEnJeu => CartesRestantes > 0;

        /// <summary>La prochaine carte que ce joueur perdra.</summary>
        public Carte ProchaineCarteAPerdre => cartes.FirstOrDefault(c => !c.Perdue);

        /// <summary>Vrai si le joueur possède encore cette carte, face cachée.</summary>
        public bool AEncore(string idCarte) => cartes.Any(c => !c.Perdue && c.Definition.Id == idCarte);

        public bool EstLoup =>
            EstEnJeu && (EstDevenuLoup || (Race != null && Race.Definition.Id == IdsCartes.LoupGarou));

        internal void RemplacerPouvoir(DefinitionCarte nouveau)
        {
            Pouvoir.Definition = nouveau;
        }

        public override string ToString() => Pseudo;
    }
}
