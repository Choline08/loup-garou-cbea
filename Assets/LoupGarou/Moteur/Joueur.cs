using System.Collections.Generic;
using System.Linq;

namespace LoupGarou.Moteur
{
    public sealed partial class Joueur
    {
        public int Id { get; }
        public string Pseudo { get; }

        /// <summary>Place autour du cercle (0, 1, 2…), dans le sens des aiguilles d'une montre : le joueur à gauche de n est n + 1.</summary>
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

        /// <summary>Vrai pour l'Enfant sauvage devenu loup et pour un joueur infecté.</summary>
        public bool EstDevenuLoup { get; internal set; }

        /// <summary>Chien-loup : vrai s'il a choisi d'être un loup, faux un villageois, null pas encore choisi.</summary>
        public bool? ChoisitLoup { get; internal set; }

        /// <summary>Fossoyeur : le Pouvoir qu'il a déterré et qu'il garde tant qu'il a sa carte (null sinon).</summary>
        public DefinitionCarte PouvoirDeterre { get; internal set; }

        /// <summary>
        /// Puni par la mort de l'Ancien : son Pouvoir, même déterré, ne marche plus jusqu'à la fin. La carte reste une vie.
        /// </summary>
        public bool SansPouvoir { get; internal set; }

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

        /// <summary>Vrai si ce Pouvoir vient de la terre : le joueur est le Fossoyeur, encore en possession de sa carte.</summary>
        public bool ADeterre(string idPouvoir) =>
            PouvoirDeterre != null && PouvoirDeterre.Id == idPouvoir && AEncore(IdsCartes.Fossoyeur);

        public bool EstLoup => EstEnJeu && EstOuEtaitLoup;

        /// <summary>Vrai aussi pour un loup éliminé.</summary>
        internal bool EstOuEtaitLoup =>
            EstDevenuLoup || ARace(IdsCartes.LoupGarou) || ARace(IdsCartes.InfectePereDesLoups) || ARace(IdsCartes.LoupBlanc)
            || ARace(IdsCartes.GrandMechantLoup)
            || (ARace(IdsCartes.ChienLoup) && ChoisitLoup == true);

        bool ARace(string id) => Race != null && Race.Definition.Id == id;

        public override string ToString() => Pseudo;
    }
}
