using LoupGarou.Salon;
using UnityEngine;

namespace LoupGarou.Ecran
{
    /// <summary>
    /// L'écran du joueur pendant la partie : ses cartes face cachée, qu'il touche pour les révéler
    /// et retouche pour les cacher. Dessiné par EcranAccueil : rien à ajouter dans la scène.
    /// </summary>
    sealed class AffichageJoueur
    {
        const float Marge = 16, Ecart = 14;

        readonly CartesEnMain main = new CartesEnMain();
        readonly AnimationsJoueur animations;
        float finConfirmation;

        public AffichageJoueur() => animations = new AnimationsJoueur(main);

        public bool EnPartie => main.Etat != null;

        public void Actualiser(EtatJoueur etat, float secondes)
        {
            main.Actualiser(etat);
            animations.Avancer(secondes);
        }

        public void ToutCacher()
        {
            main.ToutCacher();
            animations.RetournerSansAttendre();
        }

        /// <summary>Dessine tout l'écran. Renvoie vrai si le joueur demande à quitter la salle.</summary>
        public bool Dessiner(float largeur, float hauteur)
        {
            bool nuit = main.Etat.Moment == MomentPartie.Nuit;
            bool quitter = false;
            // Quand la nuit tombe, les cartes ont déjà disparu : seul le décor du jour s'efface.
            if (nuit) Theme.Decor(new Rect(0, 0, largeur, hauteur), "fond-jour", Theme.Creme);
            else quitter = DessinerJour(main.Etat, largeur, hauteur);
            if (animations.Nuit > 0) DessinerNuit(largeur, hauteur, DessinCarte.Doux(animations.Nuit));
            return quitter;
        }

        /// <summary>Décor sombre : les écrans ne doivent pas éclairer la pièce. Le même pour tous.</summary>
        void DessinerNuit(float largeur, float hauteur, float opacite)
        {
            Theme.VillageLaNuit(new Rect(0, 0, largeur, hauteur), 0.4f, opacite, animations.Lune);
            var gris = new Color(0.62f, 0.59f, 0.5f, opacite);
            DessinCarte.Titre(new Rect(Marge, hauteur * 0.35f, largeur - 2 * Marge, 60), "Le village dort", 42, gris);
            DessinCarte.Texte(new Rect(Marge, hauteur * 0.35f + 64, largeur - 2 * Marge, 50), "Ferme les yeux et écoute le MJ.", 18, gris);
        }

        bool DessinerJour(EtatJoueur etat, float largeur, float hauteur)
        {
            Theme.Decor(new Rect(0, 0, largeur, hauteur), "fond-jour", Theme.Creme);
            float large = largeur - 2 * Marge, y = Marge;
            // Ce qui est écrit en haut est public : rien ici ne doit trahir le joueur.
            DessinCarte.Titre(new Rect(Marge, y, large, 44), TexteDuMoment(etat), 32,
                etat.Moment == MomentPartie.Vote ? Theme.Rouge : Theme.Noir);
            y += 50;
            var bandeau = new Rect(Marge, y, large, 32);
            DessinCarte.Fond(bandeau, Theme.Rouge);
            DessinCarte.Texte(bandeau, TexteDesVies(etat), 18, Theme.Creme, true);
            y += 32 + Ecart;

            const float hauteurNotes = 64, hauteurQuitter = 40;
            float place = hauteur - y - hauteurNotes - hauteurQuitter - 2 * Ecart - Marge;
            if (main.NotesVisibles)
            {
                DessinerNotes(etat, new Rect(Marge, y, large, hauteur - y - Marge));
                return false;
            }

            int n = etat.Cartes.Count;
            float l = Mathf.Max(60, Mathf.Min((large - (n - 1) * Ecart) / Mathf.Max(n, 1), place * DessinCarte.Proportion, 420));
            float h = l / DessinCarte.Proportion;
            float x = (largeur - n * l - (n - 1) * Ecart) / 2;
            for (int i = 0; i < n; i++)
            {
                var carte = etat.Cartes[i];
                var cadre = new Rect(x + i * (l + Ecart), y, l, h);
                DessinCarte.Retournee(cadre, carte, animations.Face(i), animations.Perte(i));
                if (GUI.Button(cadre, GUIContent.none, GUIStyle.none)) main.Toucher(i);
            }
            y += h + Ecart;

            // Ce bouton existe chez tous les joueurs, même sans note : le voir n'apprend rien aux voisins.
            if (GUI.Button(new Rect(Marge, y, large, hauteurNotes), "Mes notes", new GUIStyle(Theme.Principal) { fontSize = 22 }))
                main.ToucherNotes();

            // Deux touches pour quitter : un doigt posé par erreur ne doit pas faire sortir de la partie.
            bool confirmer = Time.realtimeSinceStartup < finConfirmation;
            if (!GUI.Button(new Rect(largeur / 2 - 130, hauteur - Marge - 32, 260, 32),
                    confirmer ? "Touche encore pour quitter" : "Quitter la salle")) return false;
            finConfirmation = confirmer ? 0 : Time.realtimeSinceStartup + 3;
            return confirmer;
        }

        /// <summary>Les rappels remplacent les cartes à l'écran ; toucher la feuille la referme.</summary>
        void DessinerNotes(EtatJoueur etat, Rect feuille)
        {
            var encre = Theme.Noir;
            DessinCarte.Fond(feuille, Theme.Noir);
            DessinCarte.Fond(new Rect(feuille.x + 3, feuille.y + 3, feuille.width - 6, feuille.height - 6), Theme.Creme);
            float x = feuille.x + 14, large = feuille.width - 28;
            DessinCarte.Titre(new Rect(x, feuille.y + 8, large, 36), "Mes notes", 28, Theme.Rouge);
            DessinCarte.Texte(new Rect(x, feuille.y + 46, large, feuille.height - 86),
                etat.Notes.Count > 0 ? string.Join("\n\n", etat.Notes) : "Rien à te rappeler pour l'instant.", 18, encre);
            DessinCarte.Texte(new Rect(x, feuille.yMax - 36, large, 28), "Touche pour cacher", 14, encre);
            if (GUI.Button(feuille, GUIContent.none, GUIStyle.none)) main.ToucherNotes();
        }

        static string TexteDuMoment(EtatJoueur etat)
        {
            switch (etat.Moment)
            {
                case MomentPartie.Distribution: return "Découvre tes cartes en secret";
                case MomentPartie.Vote: return "Vote en cours";
                case MomentPartie.Fin: return "Fin de la partie";
                default: return "Le village est réveillé";
            }
        }

        static string TexteDesVies(EtatJoueur etat)
        {
            string texte = etat.Vies == 0 ? "Tu n'as plus de vie" : etat.Vies == 1 ? "1 vie" : etat.Vies + " vies";
            if (etat.EstMaire) texte += "  –  Maire du village";
            if (etat.NeVotePlus) texte += "  –  Tu ne votes plus";
            return texte;
        }
    }
}
