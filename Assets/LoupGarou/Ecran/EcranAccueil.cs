using LoupGarou.Salon;
using LoupGarou.Reseau;
using UnityEngine;

namespace LoupGarou.Ecran
{
    /// <summary>
    /// Premier écran : « Je suis le MJ » ou « Je suis un joueur ». Côté joueur, il sert aussi de
    /// salle d'attente, puis affiche les cartes du joueur pendant la partie (AffichageJoueur).
    /// À placer sur un GameObject de la scène, avec ou sans EcranMJ.
    /// </summary>
    public sealed class EcranAccueil : MonoBehaviour
    {
        const string ClePseudo = "LoupGarou.Pseudo";

        EcranMJ ecranMJ;
        EntreeJoueur entree;
        readonly AffichageJoueur affichage = new AffichageJoueur();
        string code = "", pseudo = "";
        float zoom = 1f;
        bool demanderFermeture, fermeture;

        // La partie que le MJ a laissée sur cet appareil, et ce qu'il saisit pour la reprendre
        Sauvegarde reprise;
        string codeSalle = "", codeSecret = "", refusReprise;
        float finConfirmationAbandon;
        readonly GlisserDuDoigt doigt = new GlisserDuDoigt();
        Vector2 defilement;
        GUIStyle titre, texte, principal, bouton, champ, erreur;

        void Awake()
        {
            // L'écran du MJ attend que l'on ait choisi ce rôle.
            ecranMJ = GetComponent<EcranMJ>();
            if (ecranMJ != null) ecranMJ.enabled = false;
        }

        void Start()
        {
            affichage.EnvoyerBulletin = b => { if (entree != null) entree.Voter(b); };
            affichage.EnvoyerChoix = v => { if (entree != null) entree.ChoisirCarte(v); };
            zoom = PageWeb.Zoom();
            pseudo = PlayerPrefs.GetString(ClePseudo, "");
            ReprendreApresRechargement();
        }

        /// <summary>Au-delà, une place gardée par l'onglet vient d'une autre partie.</summary>
        static readonly System.TimeSpan DureeDeLaMarque = System.TimeSpan.FromHours(12);

        /// <summary>
        /// Safari recharge souvent une page laissée en arrière-plan. Dans le même onglet, chacun retrouve alors sa place
        /// sans rien ressaisir ; les deux codes du MJ servent si l'onglet a été fermé.
        /// </summary>
        void ReprendreApresRechargement()
        {
            if (PageWeb.Marque == EcranMJ.MarqueMJ)
            {
                var partie = EcranMJ.PartieGardee();
                if (partie == null) return;
                OuvrirEcranMJ();
                ecranMJ.Reprendre(partie);
                return;
            }
            var place = PageWeb.Marque.Split('\n');
            if (place.Length != 3 || !long.TryParse(place[2], out long date)
                || System.DateTime.UtcNow.Ticks - date > DureeDeLaMarque.Ticks) return;
            code = place[0];
            pseudo = place[1];
            entree = gameObject.AddComponent<EntreeJoueur>();
            entree.RevenirApresRechargement(code, pseudo);
        }

        /// <summary>La place du joueur, tant qu'il ne quitte pas la salle.</summary>
        void MarquerLOnglet()
        {
            if (entree == null || entree.CodeSalle == null)
            {
                PageWeb.Marque = "";
                return;
            }
            var place = entree.CodeSalle + "\n" + entree.Pseudo + "\n";
            if (!PageWeb.Marque.StartsWith(place, System.StringComparison.Ordinal))
                PageWeb.Marque = place + System.DateTime.UtcNow.Ticks;
        }

        /// <summary>Le téléphone est verrouillé ou l'on change d'application : les cartes se recachent.</summary>
        void OnApplicationPause(bool enPause)
        {
            if (enPause) affichage.ToutCacher();
        }

        void Update()
        {
            PageWeb.Actualiser();
            PageWeb.GarderAllume(entree != null || PartieEnAttente);
            float absence = PageWeb.Absence();
            if (absence > 0 && entree != null) entree.AuRetour(absence);
            if (ecranMJ != null) ecranMJ.AuRetour(absence);
            if (!PartieEnAttente) MarquerLOnglet();
            // Le MJ devient joueur : on attend que sa salle soit fermée avant de se connecter ailleurs.
            if (fermeture && ecranMJ.Abandonner())
            {
                fermeture = false;
                Destroy(ecranMJ);
                ecranMJ = null;
                entree = gameObject.AddComponent<EntreeJoueur>();
            }
            if (PageWeb.VientDEtreCachee()) affichage.ToutCacher();
            affichage.CodeSalle = entree != null ? entree.CodeSalle : null;
            affichage.Actualiser(entree != null ? entree.MaPartie : null, Time.unscaledDeltaTime);
        }

        void OnGUI()
        {
            ToucherUnique.Filtrer();
            Theme.Appliquer();
            if (affichage.EnPartie)
            {
                if (affichage.Dessiner()) entree.Quitter();
                return;
            }
            PreparerStyles();
            GUI.matrix = Matrix4x4.Scale(new Vector3(zoom, zoom, 1f));
            float largeur = Screen.width / zoom, hauteur = Screen.height / zoom;
            defilement.y -= doigt.Deplacement();

            Theme.Decor(new Rect(0, 0, largeur, hauteur), "fond-accueil", Theme.Rouge);
            // Téléphone à l'horizontale : le titre à gauche, la feuille à droite.
            bool couche = largeur > hauteur && hauteur < 500;
            float haut = DessinerEnseigne(couche ? largeur * 0.42f : largeur, hauteur, couche);

            // Le contenu est posé sur une feuille, comme les pages du recueil.
            float l = couche ? largeur * 0.58f - 16 : Mathf.Min(largeur - 32, 480);
            float h = AuChoix ? Mathf.Min(HauteurChoix, hauteur - haut - 16) : hauteur - haut - (couche ? 8 : 16);
            var feuille = new Rect(couche ? largeur * 0.42f : (largeur - l) / 2, haut, l, h);
            float bord = couche ? 10 : 16;
            if (couche && AuChoix) feuille.y = Mathf.Max(8, (hauteur - h) / 2);
            DessinCarte.Fond(feuille, Theme.Noir);
            DessinCarte.Fond(new Rect(feuille.x + 3, feuille.y + 3, l - 6, h - 6), Theme.Creme);
            GUILayout.BeginArea(new Rect(feuille.x + bord, feuille.y + bord, l - 2 * bord, h - 2 * bord));
            defilement = GUILayout.BeginScrollView(defilement);
            PageWeb.DebutZone(largeur, hauteur, new Vector2(feuille.x + bord, feuille.y + bord), defilement);

            if (reprise != null) DessinerReprise();
            else if (entree == null) DessinerChoix();
            else if (entree.Etat != null) DessinerSalle(entree.Etat);
            else if (entree.EnCours) DessinerAttente();
            else DessinerEntree(couche);

            GUILayout.EndScrollView();
            PageWeb.FinZone();
            GUILayout.EndArea();
        }

        void PreparerStyles()
        {
            if (titre != null) return;
            titre = new GUIStyle(GUI.skin.label) { font = Theme.PoliceTitre, fontSize = 30 };
            Theme.Couleur(titre, Theme.Rouge);
            texte = new GUIStyle(GUI.skin.label) { fontSize = 20 };
            Theme.Couleur(texte, Theme.Noir);
            principal = new GUIStyle(Theme.Principal) { fontSize = 22, fixedHeight = 56 };
            bouton = new GUIStyle(GUI.skin.button) { fontSize = 22, fixedHeight = 56 };
            champ = new GUIStyle(GUI.skin.textField) { fontSize = 26, fixedHeight = 48 };
            erreur = new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.MiddleLeft };
            Theme.Couleur(erreur, Theme.Ocre);
        }

        /// <summary>Le MJ est revenu à l'accueil sans fermer sa partie ou sa salle.</summary>
        bool PartieEnAttente => ecranMJ != null && ecranMJ.EnCours;

        /// <summary>L'écran « Joueur ou MJ ».</summary>
        bool AuChoix => entree == null && reprise == null;

        /// <summary>Hauteur de la feuille sur l'écran « Joueur ou MJ ».</summary>
        float HauteurChoix => demanderFermeture || PartieEnAttente ? 268 : 184;

        /// <summary>
        /// Le titre en haut de l'écran, ou l'image Resources/LoupGarou/logo si elle existe.
        /// Renvoie la hauteur où commence le contenu.
        /// </summary>
        float DessinerEnseigne(float largeur, float hauteur, bool couche)
        {
            bool accueil = AuChoix;
            var logo = accueil ? Theme.Image("logo") : null;
            if (logo != null)
            {
                if (couche)
                {
                    GUI.DrawTexture(new Rect(16, 16, largeur - 32, hauteur - 32), logo, ScaleMode.ScaleToFit);
                    return 8;
                }
                float cote = Mathf.Min(largeur - 32, hauteur - HauteurChoix - 48);
                if (cote > 80)
                {
                    float y = Mathf.Max(16, (hauteur - HauteurChoix - 32 - cote) / 2);
                    GUI.DrawTexture(new Rect((largeur - cote) / 2, y, cote, cote), logo, ScaleMode.ScaleToFit);
                    return y + cote + 16;
                }
            }
            if (couche)
            {
                DessinCarte.Titre(new Rect(16, hauteur / 2 - 60, largeur - 32, 70), "Loup-Garou", 54, Theme.Creme);
                DessinCarte.Texte(new Rect(16, hauteur / 2 + 14, largeur - 32, 28), "V A R I A N T E   C B E A", 20, Theme.Ocre, true);
                return 8;
            }
            float haut = accueil ? Mathf.Max(16, hauteur * 0.26f) : 16;
            float taille = accueil ? 62 : 38;
            DessinCarte.Titre(new Rect(16, haut, largeur - 32, taille * 1.3f), "Loup-Garou", taille, Theme.Creme);
            haut += taille * 1.3f;
            if (!accueil) return haut + 8;
            DessinCarte.Texte(new Rect(16, haut, largeur - 32, 28), "V A R I A N T E   C B E A", 20, Theme.Ocre, true);
            return haut + 28 + 24;
        }

        void DessinerChoix()
        {
            if (fermeture)
            {
                GUILayout.Label("Fermeture de la salle…", titre);
                return;
            }
            if (demanderFermeture)
            {
                GUILayout.Label("Devenir joueur ? Ta partie de MJ sera abandonnée et sa salle fermée pour tout le monde.", texte);
                GUILayout.Space(8);
                if (GUILayout.Button("Non, garder ma partie", principal)) demanderFermeture = false;
                GUILayout.Space(8);
                if (GUILayout.Button("Oui, abandonner", bouton))
                {
                    demanderFermeture = false;
                    fermeture = true;
                }
                return;
            }
            bool attente = PartieEnAttente;
            if (attente)
            {
                GUILayout.Label("Ta partie de MJ est gardée. Si la salle est ouverte, les joueurs y restent connectés.", texte);
                GUILayout.Space(8);
                if (GUILayout.Button("Reprendre ma partie de MJ", principal)) OuvrirEcranMJ();
                GUILayout.Space(12);
            }
            if (GUILayout.Button("Je suis un joueur", attente ? bouton : principal))
            {
                if (attente) demanderFermeture = true;
                else entree = gameObject.AddComponent<EntreeJoueur>();
            }
            if (attente) return;
            GUILayout.Space(12);
            if (!GUILayout.Button("Je suis le MJ", bouton)) return;
            reprise = EcranMJ.PartieGardee();
            codeSalle = codeSecret = "";
            refusReprise = null;
            if (reprise == null) OuvrirEcranMJ();
        }

        /// <summary>La page du MJ s'est fermée en pleine partie : avec les deux codes, il revient exactement où il en était.</summary>
        void DessinerReprise()
        {
            GUILayout.Label("Reprendre ta partie ?", titre);
            int joueurs = reprise.Salle.Preparation.Pseudos.Count;
            GUILayout.Label($"Une partie à {joueurs} joueur{(joueurs > 1 ? "s" : "")} est gardée sur cet appareil. Dernière action : {reprise.Date:HH'h'mm}.", texte);
            if (refusReprise != null) GUILayout.Label(refusReprise, erreur);
            if (reprise.Code.Length > 0)
            {
                GUILayout.Label("Code de la salle (les joueurs l'ont sur leur écran)", texte);
                codeSalle = PageWeb.Champ("Code de la salle", codeSalle, 12, champ, majuscules: true).ToUpperInvariant();
            }
            GUILayout.Label("Ton code secret de MJ", texte);
            codeSecret = PageWeb.Champ("Code secret", codeSecret, 8, champ);
            GUILayout.Space(12);
            if (GUILayout.Button("Reprendre la partie", principal))
            {
                refusReprise = reprise.Refus(codeSalle, codeSecret);
                if (refusReprise != null) return;
                var partie = reprise;
                reprise = null;
                OuvrirEcranMJ();
                ecranMJ.Reprendre(partie);
                return;
            }
            GUILayout.Space(12);
            // Deux touches : la partie gardée est effacée pour de bon.
            bool confirmer = Time.realtimeSinceStartup < finConfirmationAbandon;
            if (GUILayout.Button(confirmer ? "Touche encore pour l'effacer" : "Commencer une autre partie", bouton))
            {
                finConfirmationAbandon = confirmer ? 0 : Time.realtimeSinceStartup + 3;
                if (confirmer)
                {
                    reprise = null;
                    EcranMJ.OublierLaPartie();
                    OuvrirEcranMJ();
                    return;
                }
            }
            GUILayout.Space(12);
            if (GUILayout.Button("Retour", bouton)) reprise = null;
        }

        void OuvrirEcranMJ()
        {
            if (ecranMJ == null) ecranMJ = gameObject.AddComponent<EcranMJ>();
            ecranMJ.enabled = true;
            enabled = false;
        }

        void DessinerEntree(bool couche)
        {
            GUILayout.Label("Rejoindre une partie", titre);
            if (entree.Erreur != null) GUILayout.Label(entree.Erreur, erreur);
            if (entree.Detail != null) GUILayout.Label(entree.Detail, texte);
            if (entree.PeutRevenir && GUILayout.Button("Revenir dans la partie", principal)) entree.Revenir();

            GUILayout.Space(12);
            GUILayout.Label("Code donné par le MJ", texte);
            code = PageWeb.Champ("Code", code, 12, champ, majuscules: true).ToUpperInvariant();
            GUILayout.Label("Ton pseudo", texte);
            pseudo = PageWeb.Champ("Pseudo", pseudo, SalleAttente.LongueurPseudoMax, champ);
            GUILayout.Space(12);
            // À l'horizontale, la place manque en hauteur : les deux boutons sont côte à côte.
            if (couche) GUILayout.BeginHorizontal();
            if (GUILayout.Button("Rejoindre", principal))
            {
                PlayerPrefs.SetString(ClePseudo, pseudo);
                entree.Rejoindre(code, pseudo);
            }
            GUILayout.Space(12);
            if (GUILayout.Button("Retour", bouton))
            {
                Destroy(entree);
                entree = null;
            }
            if (couche) GUILayout.EndHorizontal();
        }

        void DessinerAttente()
        {
            GUILayout.Label(entree.RetourEnCours ? "Connexion perdue, je te reconnecte…" : "Connexion en cours…", titre);
            if (entree.RetourEnCours)
            {
                GUILayout.Label("Ta place est gardée. Si c'est le MJ qui a perdu la connexion, laisse cette page ouverte : tu reviendras dans la partie tout seul.", texte);
                GUILayout.Label($"Code de la salle, si le MJ te le demande : {entree.CodeSalle}", texte);
            }
            else GUILayout.Label(entree.Etape, texte);
            GUILayout.Space(20);
            if (GUILayout.Button("Annuler", bouton)) entree.Annuler();
        }

        void DessinerSalle(EtatSalle etat)
        {
            GUILayout.Label($"Bienvenue {etat.TonPseudo}", titre);
            GUILayout.Label($"Salle {entree.CodeSalle}", new GUIStyle(texte) { fontSize = 16 });
            GUILayout.Label(etat.PartieLancee
                ? "La partie commence. Tes cartes arrivent…"
                : "Tu es dans la salle. Le MJ va bientôt lancer la partie. Les cartes s'affichent à l'horizontale : tourne ton téléphone.", texte);
            GUILayout.Space(12);
            GUILayout.Label($"Joueurs ({etat.Pseudos.Count})", titre);
            foreach (var p in etat.Pseudos) GUILayout.Label("• " + p, texte);
            GUILayout.Space(20);
            if (GUILayout.Button("Quitter la salle", bouton)) entree.Quitter();
        }
    }
}
