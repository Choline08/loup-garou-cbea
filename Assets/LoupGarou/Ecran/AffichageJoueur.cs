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

        static readonly Color Fond = new Color(0.09f, 0.1f, 0.16f);

        readonly CartesEnMain main = new CartesEnMain();
        float finConfirmation;

        public bool EnPartie => main.Etat != null;

        public void Actualiser(EtatJoueur etat) => main.Actualiser(etat);

        public void ToutCacher() => main.ToutCacher();

        /// <summary>Dessine tout l'écran. Renvoie vrai si le joueur demande à quitter la salle.</summary>
        public bool Dessiner(float largeur, float hauteur)
        {
            var etat = main.Etat;
            if (etat.Moment == MomentPartie.Nuit)
            {
                DessinCarte.Fond(new Rect(0, 0, largeur, hauteur), Color.black);
                var gris = new Color(0.55f, 0.55f, 0.6f);
                DessinCarte.Texte(new Rect(Marge, hauteur * 0.35f, largeur - 2 * Marge, 60), "Le village dort", 34, gris, true);
                DessinCarte.Texte(new Rect(Marge, hauteur * 0.35f + 64, largeur - 2 * Marge, 50), "Ferme les yeux et écoute le MJ.", 18, gris);
                return false;
            }

            DessinCarte.Fond(new Rect(0, 0, largeur, hauteur), Fond);
            float large = largeur - 2 * Marge, y = Marge;
            // Ce qui est écrit en haut est public : rien ici ne doit trahir le joueur.
            DessinCarte.Texte(new Rect(Marge, y, large, 36), TexteDuMoment(etat), 24,
                etat.Moment == MomentPartie.Vote ? new Color(1f, 0.8f, 0.35f) : Color.white, true);
            y += 38;
            DessinCarte.Texte(new Rect(Marge, y, large, 26), TexteDesVies(etat), 16, Color.white);
            y += 26 + Ecart;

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
                if (main.EstVisible(i)) DessinCarte.Face(cadre, carte.Etiquette, carte.Nom, carte.Texte, carte.Perdue);
                else DessinCarte.Dos(cadre, carte.Etiquette);
                if (GUI.Button(cadre, GUIContent.none, GUIStyle.none)) main.Toucher(i);
            }
            y += h + Ecart;

            // Ce bouton existe chez tous les joueurs, même sans note : le voir n'apprend rien aux voisins.
            if (GUI.Button(new Rect(Marge, y, large, hauteurNotes), "Mes notes", new GUIStyle(GUI.skin.button) { fontSize = 20 }))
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
            var encre = new Color(0.15f, 0.12f, 0.1f);
            DessinCarte.Fond(feuille, new Color(0.97f, 0.94f, 0.86f));
            float x = feuille.x + 14, large = feuille.width - 28;
            DessinCarte.Texte(new Rect(x, feuille.y + 8, large, 34), "Mes notes", 22, encre, true);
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
