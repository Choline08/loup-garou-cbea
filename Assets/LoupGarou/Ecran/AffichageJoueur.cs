using System;
using System.Collections.Generic;
using System.Linq;
using LoupGarou.Salon;
using UnityEngine;

namespace LoupGarou.Ecran
{
    /// <summary>
    /// L'écran du joueur pendant la partie, toujours à l'horizontale : ses cartes face cachée, qu'il touche
    /// pour les révéler en plein écran et retouche pour les cacher. Dessiné par EcranAccueil : rien à ajouter dans la scène.
    /// </summary>
    sealed class AffichageJoueur
    {
        const float Marge = 12, Ecart = 12;

        /// <summary>Taille de l'écran en unités de l'interface : tout grandit avec le téléphone.</summary>
        const float Hauteur = 360, LargeurMin = 620;

        /// <summary>Largeur minimale de la colonne de droite (moment, vies, boutons).</summary>
        const float Colonne = 240;

        readonly CartesEnMain main = new CartesEnMain();
        readonly AnimationsJoueur animations;
        readonly BulletinEnMain bulletin = new BulletinEnMain();
        readonly VolEnMain vol = new VolEnMain();
        float finConfirmation;

        /// <summary>Le joueur a quitté la liste des noms, sans voter, pour revoir ses cartes.</summary>
        bool cartesPendantLeVote;
        bool listeAffichee;

        int numeroResultat;
        bool resultatVisible;

        /// <summary>Appelé quand le joueur confirme son vote : à envoyer au MJ.</summary>
        public Action<BulletinJoueur> EnvoyerBulletin { get; set; }

        /// <summary>Appelé quand le Voleur confirme son choix : à envoyer au MJ.</summary>
        public Action<ChoixVoleurJoueur> EnvoyerVol { get; set; }

        public AffichageJoueur() => animations = new AnimationsJoueur(main);

        public bool EnPartie => main.Etat != null;

        public void Actualiser(EtatJoueur etat, float secondes)
        {
            main.Actualiser(etat);
            bulletin.Actualiser(etat);
            vol.Actualiser(etat);
            if (!bulletin.DoitChoisir) cartesPendantLeVote = false;
            // Quand la liste des noms s'ouvre, les cartes se recachent : elles ne doivent pas
            // réapparaître face visible au moment où le joueur confirme.
            bool liste = bulletin.DoitChoisir && !cartesPendantLeVote;
            if (liste && !listeAffichee) main.ToutCacher();
            listeAffichee = liste;

            // Un nouveau résultat s'ouvre tout seul, une fois ; un bouton permet de le revoir.
            var resultat = etat?.Resultat;
            if (resultat == null) numeroResultat = 0;
            else if (resultat.Numero != numeroResultat)
            {
                numeroResultat = resultat.Numero;
                resultatVisible = true;
                main.ToutCacher();
            }
            animations.Avancer(secondes);
        }

        public void ToutCacher()
        {
            main.ToutCacher();
            bulletin.Cacher();
            vol.Cacher();
            animations.RetournerSansAttendre();
        }

        /// <summary>
        /// Dessine tout l'écran, à l'horizontale. Renvoie vrai si le joueur demande à quitter la salle.
        /// Safari ne permet pas à une page de tourner l'écran : quand le téléphone est debout (ou que sa
        /// rotation est verrouillée), c'est donc le dessin qui est tourné d'un quart de tour.
        /// Ne pas employer de GUI.BeginGroup, BeginArea ou défilement ici : Unity les découpe de travers
        /// quand le dessin est tourné.
        /// </summary>
        public bool Dessiner()
        {
            float l = Screen.width, h = Screen.height;
            bool debout = h > l;
            float echelle = Mathf.Min(Mathf.Min(l, h) / Hauteur, Mathf.Max(l, h) / LargeurMin);
            var avant = GUI.matrix;
            GUI.matrix = debout
                ? Matrix4x4.TRS(new Vector3(l, 0, 0), Quaternion.Euler(0, 0, 90), new Vector3(echelle, echelle, 1))
                : Matrix4x4.Scale(new Vector3(echelle, echelle, 1));
            bool quitter = Dessiner(Mathf.Max(l, h) / echelle, Mathf.Min(l, h) / echelle);
            GUI.matrix = avant;
            return quitter;
        }

        bool Dessiner(float largeur, float hauteur)
        {
            bool nuit = main.Etat.Moment == MomentPartie.Nuit;
            bool quitter = false;
            // Quand la nuit tombe, les cartes ont déjà disparu : seul le décor du jour s'efface.
            if (nuit) Theme.Decor(new Rect(0, 0, largeur, hauteur), "fond-jour", Theme.Creme);
            else quitter = DessinerJour(main.Etat, largeur, hauteur);
            if (animations.Nuit > 0) DessinerNuit(largeur, hauteur, DessinCarte.Doux(animations.Nuit));
            return quitter;
        }

        /// <summary>
        /// Décor sombre : les écrans ne doivent pas éclairer la pièce. Le même pour tous, sauf pour le
        /// Voleur quand le MJ l'a réveillé.
        /// </summary>
        void DessinerNuit(float largeur, float hauteur, float opacite)
        {
            Theme.VillageLaNuit(new Rect(0, 0, largeur, hauteur), 0.4f, opacite, animations.Lune);
            var gris = new Color(0.62f, 0.59f, 0.5f, opacite);
            if (vol.Offre != null && animations.Nuit >= 1)
            {
                DessinerVol(new Rect(Marge, Marge, largeur - 2 * Marge, hauteur - 2 * Marge), gris);
                return;
            }
            DessinCarte.Titre(new Rect(Marge, hauteur * 0.32f, largeur - 2 * Marge, 80), "Le village dort", 56, gris);
            DessinCarte.Texte(new Rect(Marge, hauteur * 0.32f + 84, largeur - 2 * Marge, 40), "Ferme les yeux et écoute le MJ.", 26, gris);
        }

        /// <summary>Le Voleur choisit parmi les cartes hors jeu. Tout reste sombre, sauf la carte sélectionnée.</summary>
        void DessinerVol(Rect zone, Color gris)
        {
            const float ecart = 10, bouton = 60;
            if (!vol.DoitChoisir)
            {
                DessinCarte.Titre(new Rect(zone.x, zone.y + zone.height * 0.35f, zone.width, 60),
                    vol.Offre.Recu ? "Le MJ a ton choix" : "Envoi de ton choix…", 38, gris);
                DessinCarte.Texte(new Rect(zone.x, zone.y + zone.height * 0.35f + 64, zone.width, 50),
                    "Ferme les yeux et écoute le MJ.", 26, gris);
                return;
            }

            // Les cartes à gauche, la consigne et les boutons à droite.
            var droite = new Rect(zone.xMax - Colonne, zone.y, Colonne, zone.height);
            DessinCarte.Titre(new Rect(droite.x, droite.y, Colonne, 90), "Quelle carte veux-tu voler ?", 34, gris);
            DessinCarte.Texte(new Rect(droite.x, droite.y + 94, Colonne, 50), "Touche une carte, puis confirme.", 20, gris);

            // Pas de défilement : on prend le nombre de colonnes qui donne les plus grandes cartes.
            int n = vol.Offre.Cartes.Count, colonnes = 1;
            float place = zone.height, libre = zone.width - Colonne - Ecart, l = 0;
            for (int c = 1; c <= n; c++)
            {
                int rangs = (n + c - 1) / c;
                float essai = Mathf.Min((libre - (c - 1) * ecart) / c, (place - (rangs - 1) * ecart) / rangs * DessinCarte.Proportion);
                if (essai <= l) continue;
                l = essai;
                colonnes = c;
            }
            float h = l / DessinCarte.Proportion, gauche = zone.x + (libre - colonnes * l - (colonnes - 1) * ecart) / 2;
            int rangees = (n + colonnes - 1) / colonnes;
            float y = zone.y + (place - rangees * h - (rangees - 1) * ecart) / 2;
            for (int i = 0; i < n; i++)
            {
                var carte = vol.Offre.Cartes[i];
                var cadre = new Rect(gauche + i % colonnes * (l + ecart), y + i / colonnes * (h + ecart), l, h);
                bool choisie = vol.Selection == carte.Id;
                if (choisie) DessinCarte.Fond(new Rect(cadre.x - 4, cadre.y - 4, l + 8, h + 8), Theme.Orange);
                DessinCarte.Face(cadre, carte.Id, carte.Etiquette, carte.Nom, carte.Texte);
                if (!choisie) DessinCarte.Fond(cadre, new Color(0, 0, 0, 0.4f));
                if (GUI.Button(cadre, GUIContent.none, GUIStyle.none)) vol.Selectionner(carte.Id);
            }

            y = zone.yMax - 2 * bouton - ecart;
            bool garde = vol.Selection == "";
            if (GUI.Toggle(new Rect(droite.x, y, Colonne, bouton), garde, "Garder ma carte Voleur",
                    new GUIStyle(GUI.skin.button) { fontSize = 20 }) != garde) vol.Selectionner("");

            var actif = GUI.enabled;
            GUI.enabled = vol.Selection != null;
            if (GUI.Button(new Rect(droite.x, zone.yMax - bouton, Colonne, bouton), "Confirmer mon choix",
                    new GUIStyle(Theme.Principal) { fontSize = 25 }))
            {
                var envoi = vol.Confirmer();
                if (envoi != null) EnvoyerVol?.Invoke(envoi);
            }
            GUI.enabled = actif;
        }

        bool DessinerJour(EtatJoueur etat, float largeur, float hauteur)
        {
            var ecran = new Rect(0, 0, largeur, hauteur);
            var zone = new Rect(Marge, Marge, largeur - 2 * Marge, hauteur - 2 * Marge);
            Theme.Decor(ecran, "fond-jour", Theme.Creme);

            if (listeAffichee)
            {
                DessinerListe(zone);
                return false;
            }
            if (bulletin.Scrutin == null && etat.Resultat != null && resultatVisible)
            {
                if (Feuille(zone, etat.Resultat.Titre, etat.Resultat.Lignes, "Aucune voix.", "Touche pour fermer"))
                    resultatVisible = false;
                return false;
            }
            if (main.NotesVisibles)
            {
                DessinerNotes(etat, zone);
                return false;
            }

            int grande = CarteEnGrand(etat);
            if (grande >= 0)
            {
                DessinCarte.GrandeRetournee(ecran, etat.Cartes[grande], animations.Face(grande), animations.Perte(grande));
                // Pendant que la carte se referme, un toucher de trop ne doit pas la rouvrir.
                if (GUI.Button(ecran, GUIContent.none, GUIStyle.none) && main.EnGrand == grande) main.Toucher(grande);
                return false;
            }

            // Les cartes à gauche, sur toute la hauteur ; le reste dans une colonne à droite.
            int n = etat.Cartes.Count;
            float l = Mathf.Min((zone.width - Colonne - n * Ecart) / Mathf.Max(n, 1), zone.height * DessinCarte.Proportion);
            float h = l / DessinCarte.Proportion;
            for (int i = 0; i < n; i++)
            {
                var cadre = new Rect(zone.x + i * (l + Ecart), zone.center.y - h / 2, l, h);
                DessinCarte.Retournee(cadre, etat.Cartes[i], animations.Face(i), animations.Perte(i));
                if (GUI.Button(cadre, GUIContent.none, GUIStyle.none)) main.Toucher(i);
            }

            float x = zone.x + n * (l + Ecart), large = zone.xMax - x, y = zone.y;
            // Ce qui est écrit ici est public : rien ne doit trahir le joueur.
            DessinCarte.Titre(new Rect(x, y, large, 84), TexteDuMoment(etat), 36,
                etat.Moment == MomentPartie.Vote ? Theme.Rouge : Theme.Noir);
            y += 90;
            var bandeau = new Rect(x, y, large, 40);
            DessinCarte.Fond(bandeau, Theme.Rouge);
            DessinCarte.Texte(new Rect(x + 6, y, large - 12, 40), TexteDesVies(etat), 22, Theme.Creme, true);
            y += 40 + Ecart;
            if (bulletin.Scrutin != null) DessinerSuiviDuVote(new Rect(x, y, large, 54));
            else if (etat.Resultat != null && Bandeau(new Rect(x, y, large, 54), "Résultat du vote", "Voir")) resultatVisible = true;

            // Ce bouton existe chez tous les joueurs, même sans note : le voir n'apprend rien aux voisins.
            const float quitter = 40, notes = 68;
            if (GUI.Button(new Rect(x, zone.yMax - quitter - Ecart - notes, large, notes), "Mes notes", new GUIStyle(Theme.Principal) { fontSize = 26 }))
                main.ToucherNotes();

            // Deux touches pour quitter : un doigt posé par erreur ne doit pas faire sortir de la partie.
            bool confirmer = Time.realtimeSinceStartup < finConfirmation;
            if (!GUI.Button(new Rect(x, zone.yMax - quitter, large, quitter),
                    confirmer ? "Touche encore pour quitter" : "Quitter la salle")) return false;
            finConfirmation = confirmer ? 0 : Time.realtimeSinceStartup + 3;
            return confirmer;
        }

        /// <summary>La carte à dessiner en plein écran, y compris pendant qu'elle se referme ; −1 s'il n'y en a pas.</summary>
        int CarteEnGrand(EtatJoueur etat)
        {
            if (main.EnGrand is int ouverte) return ouverte;
            for (int i = 0; i < etat.Cartes.Count; i++)
                if (!etat.Cartes[i].Perdue && animations.Face(i) > 0) return i;
            return -1;
        }

        /// <summary>
        /// Les noms remplacent les cartes. Tous les votants voient la même disposition ; le nom choisi
        /// disparaît de l'écran dès que le vote est confirmé.
        /// </summary>
        void DessinerListe(Rect zone)
        {
            const float ecart = 8, bas = 44, valider = 72;
            var scrutin = bulletin.Scrutin;
            var droite = new Rect(zone.xMax - Colonne, zone.y, Colonne, zone.height);
            DessinCarte.Titre(new Rect(droite.x, droite.y, Colonne, 96),
                scrutin.EstElection ? "Qui sera maire ?" : "Qui veux-tu éliminer ?", 38, Theme.Noir);
            DessinCarte.Texte(new Rect(droite.x, droite.y + 100, Colonne, 60), "Cache ton écran, puis touche un nom.", 22, Theme.Noir);
            zone.width -= Colonne + Ecart;

            // Pas de défilement : deux colonnes, ou trois si les noms sont trop serrés pour le doigt.
            float y = zone.y, place = zone.height, ligne = 0;
            int colonnes = 1, lignes = 0;
            while (colonnes < 3 && ligne < 40)
            {
                colonnes++;
                lignes = (scrutin.Candidats.Count + colonnes - 1) / colonnes + (scrutin.AbstentionPermise ? 1 : 0);
                ligne = Mathf.Min(64, (place - (lignes - 1) * ecart) / lignes);
            }
            float l = (zone.width - (colonnes - 1) * ecart) / colonnes;
            for (int i = 0; i < scrutin.Candidats.Count; i++)
                Choix(new Rect(zone.x + i % colonnes * (l + ecart), y + i / colonnes * (ligne + ecart), l, ligne),
                    scrutin.Candidats[i], scrutin.Candidats[i]);
            y += lignes * (ligne + ecart);
            if (scrutin.AbstentionPermise) Choix(new Rect(zone.x, y - ligne - ecart, zone.width, ligne), "Je m'abstiens", "");

            var actif = GUI.enabled;
            GUI.enabled = bulletin.Selection != null;
            if (GUI.Button(new Rect(droite.x, zone.yMax - bas - ecart - valider, Colonne, valider), "Confirmer mon vote", new GUIStyle(Theme.Principal) { fontSize = 25 }))
            {
                var envoi = bulletin.Confirmer();
                if (envoi != null) EnvoyerBulletin?.Invoke(envoi);
            }
            GUI.enabled = actif;

            if (!GUI.Button(new Rect(droite.x, zone.yMax - bas, Colonne, bas),
                    bulletin.Modifie ? "Garder mon vote précédent" : "Revoir mes cartes d'abord")) return;
            if (bulletin.Modifie) bulletin.AnnulerModification();
            else
            {
                bulletin.Cacher();
                cartesPendantLeVote = true;
            }
        }

        void Choix(Rect zone, string texte, string choix)
        {
            bool choisi = bulletin.Selection == choix;
            var style = new GUIStyle(GUI.skin.button) { fontSize = 24, wordWrap = false };
            style.padding = new RectOffset(4, 4, 0, 0);
            var contenu = new GUIContent(texte);
            while (style.fontSize > 10 && style.CalcSize(contenu).x > zone.width) style.fontSize--;
            if (GUI.Toggle(zone, choisi, contenu, style) != choisi) bulletin.Selectionner(choix);
        }

        /// <summary>Une ligne au-dessus des cartes : elle ne montre jamais pour qui le joueur a voté.</summary>
        void DessinerSuiviDuVote(Rect zone)
        {
            string texte = cartesPendantLeVote ? "Tu n'as pas encore voté" : bulletin.EnvoiEnCours ? "Envoi de ton vote…" : "Ton vote est enregistré";
            if (!Bandeau(zone, texte, cartesPendantLeVote ? "Voter" : "Modifier")) return;
            if (cartesPendantLeVote) cartesPendantLeVote = false;
            else bulletin.Modifier();
        }

        /// <summary>Une ligne d'information avec un bouton à droite. Renvoie vrai si on le touche.</summary>
        static bool Bandeau(Rect zone, string texte, string action)
        {
            const float bouton = 92;
            DessinCarte.Fond(zone, Theme.Vert);
            DessinCarte.Texte(new Rect(zone.x + 8, zone.y, zone.width - bouton - 20, zone.height), texte, 20, Theme.Creme, true);
            return GUI.Button(new Rect(zone.xMax - bouton - 5, zone.y + 5, bouton, zone.height - 10), action);
        }

        /// <summary>Les rappels remplacent les cartes à l'écran ; toucher la feuille la referme.</summary>
        void DessinerNotes(EtatJoueur etat, Rect feuille)
        {
            if (Feuille(feuille, "Mes notes", etat.Notes, "Rien à te rappeler pour l'instant.", "Touche pour cacher"))
                main.ToucherNotes();
        }

        /// <summary>Une page de texte à la place des cartes, sur deux colonnes si elle est longue. Renvoie vrai si on la touche.</summary>
        static bool Feuille(Rect feuille, string titre, IReadOnlyList<string> lignes, string vide, string consigne)
        {
            var encre = Theme.Noir;
            DessinCarte.Fond(feuille, Theme.Noir);
            DessinCarte.Fond(new Rect(feuille.x + 3, feuille.y + 3, feuille.width - 6, feuille.height - 6), Theme.Creme);
            float x = feuille.x + 14, large = feuille.width - 28;
            DessinCarte.Titre(new Rect(x, feuille.y + 8, large, 48), titre, 38, Theme.Rouge);
            int colonnes = lignes.Count > 6 ? 2 : 1, parColonne = (lignes.Count + colonnes - 1) / colonnes;
            for (int c = 0; c < colonnes; c++)
                DessinCarte.Texte(new Rect(x + c * large / colonnes + 4, feuille.y + 58, large / colonnes - 8, feuille.height - 100),
                    lignes.Count == 0 ? vide : string.Join("\n", lignes.Skip(c * parColonne).Take(parColonne)), 26, encre);
            DessinCarte.Texte(new Rect(x, feuille.yMax - 36, large, 28), consigne, 18, encre);
            return GUI.Button(feuille, GUIContent.none, GUIStyle.none);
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
