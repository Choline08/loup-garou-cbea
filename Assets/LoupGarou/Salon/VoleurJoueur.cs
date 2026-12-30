using System;
using System.Collections.Generic;
using System.Linq;
using LoupGarou.MJ;
using LoupGarou.Moteur;

namespace LoupGarou.Salon
{
    /// <summary>
    /// Les cartes que le Voleur (hors jeu) ou le Fossoyeur (Pouvoirs perdus) peut prendre. Envoyées à lui
    /// seul, la nuit, entre le moment où le MJ l'appelle et celui où il valide son choix.
    /// </summary>
    public sealed class OffreCartes
    {
        public IReadOnlyList<CarteJoueur> Cartes { get; }

        /// <summary>La question posée : « Quelle carte veux-tu voler ? ».</summary>
        public string Question { get; }

        /// <summary>Le bouton pour ne rien prendre : « Garder ma carte Voleur ».</summary>
        public string Refus { get; }

        /// <summary>Le MJ a reçu le choix. Le message ne rappelle pas lequel.</summary>
        public bool Recu { get; }

        public OffreCartes(string question, string refus, IEnumerable<CarteJoueur> cartes, bool recu)
        {
            Question = question ?? "";
            Refus = refus ?? "";
            Cartes = cartes.ToList();
            Recu = recu;
        }

        /// <summary>Null si ce joueur n'est pas en train de choisir.</summary>
        public static OffreCartes Pour(PiloteMJ pilote, Joueur joueur)
        {
            if (joueur == null || pilote.JoueurQuiChoisit != joueur) return null;
            bool deterrer = PiloteMJ.Saisie(pilote.EtapeCourante) == TypeSaisie.CartePerdue;
            return new OffreCartes(deterrer ? "Quel Pouvoir veux-tu déterrer ?" : "Quelle carte veux-tu voler ?",
                deterrer ? "Attendre une autre nuit" : "Garder ma carte Voleur",
                pilote.CartesAuChoix.Select(c => CarteJoueur.De(c, pilote.Partie.Variante)),
                pilote.ChoixRecu != null);
        }
    }

    /// <summary>
    /// Envoyé au MJ par le Voleur ou le Fossoyeur. Il ne dit pas qui parle : le MJ le sait par la connexion.
    /// </summary>
    public sealed class ChoixCarteJoueur
    {
        /// <summary>Identifiant de la carte à prendre, ou vide pour ne rien prendre.</summary>
        public string Carte { get; }

        public ChoixCarteJoueur(string carte) { Carte = carte ?? ""; }

        /// <summary>Sur l'appareil du MJ : note ce choix, à valider. Faux s'il est refusé.</summary>
        public bool Deposer(PiloteMJ pilote, string pseudo)
        {
            var joueur = pilote.Partie.Joueurs.FirstOrDefault(j => string.Equals(j.Pseudo, pseudo, StringComparison.OrdinalIgnoreCase));
            var carte = Carte.Length == 0 ? null : pilote.CartesAuChoix.FirstOrDefault(c => c.Id == Carte);
            if (carte == null && Carte.Length > 0) return false;
            return pilote.RecevoirChoixDeCarte(joueur, carte);
        }
    }

    /// <summary>Sur le téléphone du Voleur ou du Fossoyeur : la carte sélectionnée, puis l'envoi.</summary>
    public sealed class ChoixEnMain
    {
        /// <summary>Les cartes proposées, ou null si ce joueur n'a rien à choisir.</summary>
        public OffreCartes Offre { get; private set; }

        /// <summary>Identifiant de la carte sélectionnée, vide pour ne rien prendre, null si rien n'est sélectionné.</summary>
        public string Selection { get; private set; }

        bool envoye;

        /// <summary>Les cartes doivent être affichées.</summary>
        public bool DoitChoisir => Offre != null && !Offre.Recu && !envoye;

        /// <summary>À appeler avec le dernier état reçu du MJ (null hors d'une partie).</summary>
        public void Actualiser(EtatJoueur etat)
        {
            if (ReferenceEquals(etat?.Offre, Offre)) return;
            Offre = etat?.Offre;
            // Le MJ n'envoie un nouvel état que s'il a changé, ou après une coupure : si le choix n'y est
            // pas noté comme reçu, il faut recommencer.
            envoye = false;
            Selection = null;
        }

        /// <summary>Sélectionne une carte, ou "" pour ne rien prendre. Retoucher la même la désélectionne.</summary>
        public void Selectionner(string carte)
        {
            if (!DoitChoisir || (carte.Length > 0 && Offre.Cartes.All(c => c.Id != carte))) return;
            Selection = Selection == carte ? null : carte;
        }

        /// <summary>Le choix à envoyer au MJ, ou null si rien n'est sélectionné.</summary>
        public ChoixCarteJoueur Confirmer()
        {
            if (!DoitChoisir || Selection == null) return null;
            var choix = new ChoixCarteJoueur(Selection);
            Selection = null;
            envoye = true;
            return choix;
        }

        /// <summary>Le téléphone est verrouillé : ne rien laisser de sélectionné.</summary>
        public void Cacher() => Selection = null;
    }
}
