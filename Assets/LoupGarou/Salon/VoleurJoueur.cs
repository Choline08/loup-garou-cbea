using System;
using System.Collections.Generic;
using System.Linq;
using LoupGarou.MJ;
using LoupGarou.Moteur;

namespace LoupGarou.Salon
{
    /// <summary>
    /// Les cartes hors jeu que le Voleur peut prendre. Envoyées à lui seul, la nuit, entre le moment
    /// où le MJ l'appelle et celui où il valide l'échange.
    /// </summary>
    public sealed class OffreVoleur
    {
        public IReadOnlyList<CarteJoueur> Cartes { get; }

        /// <summary>Le MJ a reçu le choix. Le message ne rappelle pas lequel.</summary>
        public bool Recu { get; }

        public OffreVoleur(IEnumerable<CarteJoueur> cartes, bool recu)
        {
            Cartes = cartes.ToList();
            Recu = recu;
        }

        /// <summary>Null si ce joueur n'est pas le Voleur en train de choisir.</summary>
        public static OffreVoleur Pour(PiloteMJ pilote, Joueur joueur)
        {
            if (joueur == null || pilote.VoleurQuiChoisit != joueur) return null;
            return new OffreVoleur(pilote.CartesPourLeVoleur.Select(c => CarteJoueur.De(c, pilote.Partie.Variante)),
                pilote.ChoixDuVoleur != null);
        }
    }

    /// <summary>
    /// Envoyé par le Voleur au MJ. Il ne dit pas qui parle : le MJ le sait par la connexion.
    /// </summary>
    public sealed class ChoixVoleurJoueur
    {
        /// <summary>Identifiant de la carte à prendre, ou vide pour garder la sienne.</summary>
        public string Carte { get; }

        public ChoixVoleurJoueur(string carte) { Carte = carte ?? ""; }

        /// <summary>Sur l'appareil du MJ : note ce choix, à valider. Faux s'il est refusé.</summary>
        public bool Deposer(PiloteMJ pilote, string pseudo)
        {
            var joueur = pilote.Partie.Joueurs.FirstOrDefault(j => string.Equals(j.Pseudo, pseudo, StringComparison.OrdinalIgnoreCase));
            var carte = Carte.Length == 0 ? null : pilote.CartesPourLeVoleur.FirstOrDefault(c => c.Id == Carte);
            if (carte == null && Carte.Length > 0) return false;
            return pilote.RecevoirChoixDuVoleur(joueur, carte);
        }
    }

    /// <summary>Sur le téléphone du Voleur : la carte sélectionnée, puis l'envoi.</summary>
    public sealed class VolEnMain
    {
        /// <summary>Les cartes proposées, ou null si ce joueur n'a rien à choisir.</summary>
        public OffreVoleur Offre { get; private set; }

        /// <summary>Identifiant de la carte sélectionnée, vide pour garder la sienne, null si rien n'est sélectionné.</summary>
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

        /// <summary>Sélectionne une carte, ou "" pour garder la sienne. Retoucher la même la désélectionne.</summary>
        public void Selectionner(string carte)
        {
            if (!DoitChoisir || (carte.Length > 0 && Offre.Cartes.All(c => c.Id != carte))) return;
            Selection = Selection == carte ? null : carte;
        }

        /// <summary>Le choix à envoyer au MJ, ou null si rien n'est sélectionné.</summary>
        public ChoixVoleurJoueur Confirmer()
        {
            if (!DoitChoisir || Selection == null) return null;
            var choix = new ChoixVoleurJoueur(Selection);
            Selection = null;
            envoye = true;
            return choix;
        }

        /// <summary>Le téléphone est verrouillé : ne rien laisser de sélectionné.</summary>
        public void Cacher() => Selection = null;
    }
}
