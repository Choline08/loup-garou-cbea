using System;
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
            DessinCarte.Titre(new Rect(Marge, hauteur * 0.35f, largeur - 2 * Marge, 60), "Le village dort", 42, gris);
            DessinCarte.Texte(new Rect(Marge, hauteur * 0.35f + 64, largeur - 2 * Marge, 50), "Ferme les yeux et écoute le MJ.", 18, gris);
        }

        /// <summary>Le Voleur choisit parmi les cartes hors jeu. Tout reste sombre, sauf la carte sélectionnée.</summary>
        void DessinerVol(Rect zone, Color gris)
        {
            const float ecart = 10, bouton = 54;
            if (!vol.DoitChoisir)
            {
                DessinCarte.Titre(new Rect(zone.x, zone.y + zone.height * 0.35f, zone.width, 60),
                    vol.Offre.Recu ? "Le MJ a ton choix" : "Envoi de ton choix…", 38, gris);
                DessinCarte.Texte(new Rect(zone.x, zone.y + zone.height * 0.35f + 64, zone.width, 50),
                    "Ferme les yeux et écoute le MJ.", 18, gris);
                return;
            }

            float y = zone.y;
            DessinCarte.Titre(new Rect(zone.x, y, zone.width, 44), "Quelle carte veux-tu voler ?", 32, gris);
            y += 44;
            DessinCarte.Texte(new Rect(zone.x, y, zone.width, 26), "Touche une carte, puis confirme.", 17, gris);
            y += 26 + ecart;

            // Pas de défilement : on prend le nombre de colonnes qui donne les plus grandes cartes.
            int n = vol.Offre.Cartes.Count, colonnes = 1;
            float place = zone.yMax - y - 2 * (bouton + ecart), l = 0;
            for (int c = 1; c <= n; c++)
            {
                int rangs = (n + c - 1) / c;
                float essai = Mathf.Min((zone.width - (c - 1) * ecart) / c, (place - (rangs - 1) * ecart) / rangs * DessinCarte.Proportion, 420);
                if (essai <= l) continue;
                l = essai;
                colonnes = c;
            }
            float h = l / DessinCarte.Proportion, gauche = zone.x + (zone.width - colonnes * l - (colonnes - 1) * ecart) / 2;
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
            if (GUI.Toggle(new Rect(zone.x, y, zone.width, bouton), garde, "Garder ma carte Voleur",
                    new GUIStyle(GUI.skin.button) { fontSize = 20 }) != garde) vol.Selectionner("");

            var actif = GUI.enabled;
            GUI.enabled = vol.Selection != null;
            if (GUI.Button(new Rect(zone.x, zone.yMax - bouton, zone.width, bouton), "Confirmer mon choix",
                    new GUIStyle(Theme.Principal) { fontSize = 22 }))
            {
                var envoi = vol.Confirmer();
                if (envoi != null) EnvoyerVol?.Invoke(envoi);
            }
            GUI.enabled = actif;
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

            if (listeAffichee)
            {
                DessinerListe(new Rect(Marge, y, large, hauteur - y - Marge));
                return false;
            }
            if (bulletin.Scrutin != null)
            {
                DessinerSuiviDuVote(new Rect(Marge, y, large, 48));
                y += 48 + Ecart;
            }

            else if (etat.Resultat != null)
            {
                if (resultatVisible)
                {
                    if (Feuille(new Rect(Marge, y, large, hauteur - y - Marge), etat.Resultat.Titre,
                            etat.Resultat.Lignes.Count > 0 ? string.Join("\n", etat.Resultat.Lignes) : "Aucune voix.", "Touche pour fermer"))
                        resultatVisible = false;
                    return false;
                }
                if (Bandeau(new Rect(Marge, y, large, 48), "Résultat du vote", "Voir")) resultatVisible = true;
                y += 48 + Ecart;
            }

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

        /// <summary>
        /// Les noms remplacent les cartes. Tous les votants voient la même disposition ; le nom choisi
        /// disparaît de l'écran dès que le vote est confirmé.
        /// </summary>
        void DessinerListe(Rect zone)
        {
            const float ecart = 8, bas = 40, valider = 60, question = 34, consigne = 24;
            var scrutin = bulletin.Scrutin;
            float y = zone.y;
            DessinCarte.Titre(new Rect(zone.x, y, zone.width, question),
                scrutin.EstElection ? "Qui sera maire ?" : "Qui veux-tu éliminer ?", 28, Theme.Noir);
            y += question;
            DessinCarte.Texte(new Rect(zone.x, y, zone.width, consigne), "Cache ton écran, puis touche un nom.", 17, Theme.Noir);
            y += consigne + ecart;

            // Pas de défilement : deux colonnes, ou trois si les noms sont trop serrés pour le doigt.
            float place = zone.yMax - y - valider - bas - 2 * ecart, ligne = 0;
            int colonnes = 1, lignes = 0;
            while (colonnes < 3 && ligne < 36)
            {
                colonnes++;
                lignes = (scrutin.Candidats.Count + colonnes - 1) / colonnes + (scrutin.AbstentionPermise ? 1 : 0);
                ligne = Mathf.Min(56, (place - (lignes - 1) * ecart) / lignes);
            }
            float l = (zone.width - (colonnes - 1) * ecart) / colonnes;
            for (int i = 0; i < scrutin.Candidats.Count; i++)
                Choix(new Rect(zone.x + i % colonnes * (l + ecart), y + i / colonnes * (ligne + ecart), l, ligne),
                    scrutin.Candidats[i], scrutin.Candidats[i]);
            y += lignes * (ligne + ecart);
            if (scrutin.AbstentionPermise) Choix(new Rect(zone.x, y - ligne - ecart, zone.width, ligne), "Je m'abstiens", "");

            var actif = GUI.enabled;
            GUI.enabled = bulletin.Selection != null;
            if (GUI.Button(new Rect(zone.x, y, zone.width, valider), "Confirmer mon vote", new GUIStyle(Theme.Principal) { fontSize = 22 }))
            {
                var envoi = bulletin.Confirmer();
                if (envoi != null) EnvoyerBulletin?.Invoke(envoi);
            }
            GUI.enabled = actif;

            if (!GUI.Button(new Rect(zone.x, zone.yMax - bas, zone.width, bas),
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
            var style = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = false, clipping = TextClipping.Clip };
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
            const float bouton = 110;
            DessinCarte.Fond(zone, Theme.Vert);
            DessinCarte.Texte(new Rect(zone.x + 8, zone.y, zone.width - bouton - 20, zone.height), texte, 18, Theme.Creme, true);
            return GUI.Button(new Rect(zone.xMax - bouton - 5, zone.y + 5, bouton, zone.height - 10), action);
        }

        /// <summary>Les rappels remplacent les cartes à l'écran ; toucher la feuille la referme.</summary>
        void DessinerNotes(EtatJoueur etat, Rect feuille)
        {
            if (Feuille(feuille, "Mes notes",
                    etat.Notes.Count > 0 ? string.Join("\n\n", etat.Notes) : "Rien à te rappeler pour l'instant.", "Touche pour cacher"))
                main.ToucherNotes();
        }

        /// <summary>Une page de texte par-dessus les cartes. Renvoie vrai si on la touche.</summary>
        static bool Feuille(Rect feuille, string titre, string texte, string consigne)
        {
            var encre = Theme.Noir;
            DessinCarte.Fond(feuille, Theme.Noir);
            DessinCarte.Fond(new Rect(feuille.x + 3, feuille.y + 3, feuille.width - 6, feuille.height - 6), Theme.Creme);
            float x = feuille.x + 14, large = feuille.width - 28;
            DessinCarte.Titre(new Rect(x, feuille.y + 8, large, 36), titre, 28, Theme.Rouge);
            DessinCarte.Texte(new Rect(x, feuille.y + 46, large, feuille.height - 86), texte, 18, encre);
            DessinCarte.Texte(new Rect(x, feuille.yMax - 36, large, 28), consigne, 14, encre);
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
