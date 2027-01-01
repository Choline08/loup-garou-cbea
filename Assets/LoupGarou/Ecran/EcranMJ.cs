using System.Collections.Generic;
using System.Linq;
using LoupGarou.MJ;
using LoupGarou.Moteur;
using LoupGarou.Reseau;
using LoupGarou.Salon;
using UnityEngine;

namespace LoupGarou.Ecran
{
    /// <summary>
    /// Écran du MJ. Il marche hors ligne, sur un seul appareil, ou avec une salle ouverte (SalleMJ)
    /// que les joueurs rejoignent avec un code.
    /// Interface en OnGUI : elle ne demande aucun réglage dans l'éditeur. L'habillage est dans Theme,
    /// toute la logique est dans PiloteMJ.
    /// À placer sur un GameObject vide de la scène.
    /// </summary>
    public sealed class EcranMJ : MonoBehaviour
    {
        PreparationPartie preparation = new PreparationPartie();
        SalleMJ salleMJ;
        PiloteMJ pilote;

        string nouveauPseudo = "";
        int onglet;
        int ongletPreparation;

        // Page ouverte depuis l'onglet Cartes, où le MJ choisit les 2 cartes du Voleur
        bool choixDuVoleurOuvert;
        Vector2 defilementDesCartes;
        Vector2 defilement;
        readonly GlisserDuDoigt doigt = new GlisserDuDoigt();

        // Taille de l'interface : celle de l'écran, multipliée par le réglage A− / A+
        const float LargeurTelephone = 360;
        const string CleTaille = "LoupGarou.TailleMJ";
        float zoom = 1f, taille = 1f;

        // Fenêtre ouverte par-dessus la page : le menu, le détail d'une carte, ou la vérification avant de distribuer
        bool menuOuvert, ordreAVerifier;
        bool allerAuxJoueurs;
        float hautDesJoueurs;
        DefinitionCarte carteDetaillee;

        // Onglet Joueurs
        Joueur joueurCorrige;
        bool salleDepliee;
        bool confirmerNouvellePartie;
        float finMessageCopie;
        bool codeCopie;

        // Saisie de l'étape de nuit en cours
        string idEtapeDuChoix;
        ChoixEtape choix = new ChoixEtape();

        // Aube : les pertes que le MJ vérifie
        PertesDuReveil pertesAube;

        // Jour
        Joueur selectionJour;

        // Les encarts « nuit » et « matin » s'ouvrent au réveil et se replient dès que la journée avance
        PiloteMJ.Annonce matinAffiche;
        (EtapeJour, int) avancee;
        bool nuitOuverte, matinOuvert;

        /// <summary>Marges de l'encart en cours de dessin, à retirer de la largeur de la page.</summary>
        float retrait;

        float finConfirmationAnnuler;

        // Vote dans l'application
        int urneAffichee;
        Joueur votantSaisi;
        bool detailVisible, revoteOuvert;

        // Léger fondu quand l'écran change ; il ne bloque jamais les boutons
        const float DureeFondu = 0.18f;
        object momentAffiche;
        float debutFondu = -1;

        GUISkin peau;
        GUIStyle titre, sousTitre, petit, erreur, encadre, principal, signe, voix, silence;

        /// <summary>Une salle ouverte ou une partie lancée : à ne pas perdre en revenant à l'accueil.</summary>
        public bool EnCours => pilote != null || (salleMJ != null && (salleMJ.Ouverte || salleMJ.EnCours));

        public bool SalleOuverte => salleMJ != null && salleMJ.Ouverte;

        // ==================================================================
        // Sauvegarde : si la page du MJ se ferme, il retrouve sa partie avec le code de la salle et son code secret

        const string CleSauvegarde = "LoupGarou.PartieDuMJ";
        const float PauseEntreSauvegardes = 0.5f;

        string codeSecret;
        string reglagesSauves;
        int gestesSauves = -1;
        float prochaineSauvegarde;
        Sauvegarde aReprendre;

        /// <summary>La partie laissée sur cet appareil, ou null.</summary>
        public static Sauvegarde PartieGardee() => Sauvegarde.Lire(PageWeb.Relire(CleSauvegarde), System.DateTime.Now);

        public static void OublierLaPartie()
        {
            PageWeb.Garder(CleSauvegarde, "");
            PageWeb.Marque = "";
        }

        /// <summary>Marque de l'onglet du MJ : si Safari recharge la page, la partie reprend sans redemander les codes.</summary>
        public const string MarqueMJ = "MJ";

        /// <summary>Le MJ revient après une absence de cette durée (0 = il n'est pas parti) : la salle vérifie sa connexion.</summary>
        public void AuRetour(float absence)
        {
            if (absence > 0 && salleMJ != null) salleMJ.AuRetour(absence);
        }

        /// <summary>Revient dans cette partie. Appliqué à l'image suivante, une fois cet écran prêt.</summary>
        public void Reprendre(Sauvegarde partie) => aReprendre = partie;

        void AppliquerLaReprise()
        {
            var s = aReprendre;
            aReprendre = null;
            codeSecret = s.CodeSecret;
            pilote = s.Pilote;
            preparation = s.Salle.Preparation;
            salleMJ.Salle = s.Salle;
            onglet = 0;
            // L'écran de vérification des pertes a besoin de la proposition du moteur.
            if (pilote?.AubeProposee != null) pertesAube = new PertesDuReveil(pilote.Partie, pilote.AubeProposee.PerdentUneCarte);
            if (s.Code.Length > 0) salleMJ.Reprendre(s.Code);
        }

        /// <summary>Chaque geste est gardé aussitôt ; la salle et les réglages, deux fois par seconde.</summary>
        void Sauvegarder()
        {
            if (pilote == null && salleMJ.Code == null)
            {
                // Retour à la préparation, sans salle : la partie d'avant n'est plus à reprendre.
                if (reglagesSauves != null) OublierLaPartie();
                reglagesSauves = null;
                return;
            }
            int gestes = pilote?.Enregistrement.Gestes.Count ?? 0;
            if (gestes == gestesSauves && Time.realtimeSinceStartup < prochaineSauvegarde) return;
            prochaineSauvegarde = Time.realtimeSinceStartup + PauseEntreSauvegardes;
            var o = preparation.Options;
            var reglages = string.Join("\n", salleMJ.Salle.Joueurs.Select(j => j.Jeton + j.Pseudo + j.RepriseAutorisee).Concat(preparation.Pseudos))
                + "\n" + preparation.EcrireCartes() + (salleMJ.Code, preparation.Variante, o.ModeVote, o.AbstentionPermise, o.VoixVisibles, pilote?.Enregistrement.Graine);
            if (gestes == gestesSauves && reglages == reglagesSauves) return;
            gestesSauves = gestes;
            reglagesSauves = reglages;
            PageWeb.Marque = MarqueMJ;
            PageWeb.Garder(CleSauvegarde, Sauvegarde.Ecrire(salleMJ.Code, codeSecret, salleMJ.Salle, pilote, System.DateTime.Now));
        }

        /// <summary>À noter en début de partie : rien d'autre ne permet de revenir si cette page se ferme.</summary>
        void DessinerCodeSecret()
        {
            GUILayout.Label($"Ton code secret de MJ : {codeSecret}\nNote-le et ne le montre à personne. Si cette page se ferme, il te faudra ce code" +
                            (salleMJ.Code != null ? " et celui de la salle" : "") + " pour reprendre la partie ici, sur cet appareil.", encadre);
        }

        /// <summary>Ferme la salle. À rappeler à chaque image, jusqu'à ce qu'elle renvoie vrai.</summary>
        public bool Abandonner()
        {
            pilote = null;
            OublierLaPartie();
            if (salleMJ == null) return true;
            if (salleMJ.EnCours) { salleMJ.Annuler(); return false; }
            if (salleMJ.Ouverte) { salleMJ.Fermer(); return false; }
            Destroy(salleMJ);
            salleMJ = null;
            return true;
        }

        void Start()
        {
            taille = PlayerPrefs.GetFloat(CleTaille, 1f);
            codeSecret = Sauvegarde.NouveauCodeSecret(new System.Random());

            salleMJ = gameObject.AddComponent<SalleMJ>();
            salleMJ.Salle = new SalleAttente(preparation);
            salleMJ.EtatPour = j => pilote == null ? null : EtatJoueur.Pour(pilote, j.Pseudo);
            salleMJ.SurBulletin = (j, bulletin) => { if (pilote != null) bulletin.Deposer(pilote, j.Pseudo); };
            salleMJ.SurChoixCarte = (j, vol) => { if (pilote != null) vol.Deposer(pilote, j.Pseudo); };
        }

        void Update()
        {
            PageWeb.Actualiser();
            PageWeb.GarderAllume(true);
            AuRetour(PageWeb.Absence());
            if (aReprendre != null) AppliquerLaReprise();
            Sauvegarder();
        }

        // ==================================================================
        // Boucle d'affichage

        void OnGUI()
        {
            ToucherUnique.Filtrer();
            Theme.Appliquer();
            PreparerStyles();
            GUI.skin = peau;
            // Téléphone debout : la page fait toujours la même largeur, quel que soit le modèle.
            zoom = taille * (Screen.height > Screen.width ? Screen.width / LargeurTelephone : PageWeb.Zoom());
            GUI.matrix = Matrix4x4.Scale(new Vector3(zoom, zoom, 1f));
            float largeur = Screen.width / zoom, hauteur = Screen.height / zoom;

            bool fenetre = menuOuvert || ordreAVerifier || carteDetaillee != null;
            PageWeb.ChampsCaches = fenetre;
            float glisse = doigt.Deplacement();
            if (!fenetre) defilement.y -= glisse;
            // Sous une fenêtre, la page est dessinée mais ne reçoit plus les touchers.
            var type = Event.current.type;
            if (!fenetre || type == EventType.Layout || type == EventType.Repaint) DessinerPage(largeur, hauteur);
            if (carteDetaillee != null) DessinerDetail(largeur, hauteur);
            else if (menuOuvert) DessinerMenu(largeur, hauteur);
            else if (ordreAVerifier) DessinerVerificationDeLOrdre(largeur, hauteur);
        }

        void DessinerPage(float largeur, float hauteur)
        {
            retrait = 0;
            // La carte vue par la Voyante occupe tout l'écran, sans aucune autre information,
            // pour que le MJ puisse tourner son téléphone vers elle.
            if (pilote != null && pilote.Phase == Phase.Nuit && pilote.CarteAMontrer != null)
            {
                DessinerCarteAMontrer(largeur, hauteur);
                DessinerFondu(new Rect(0, 0, largeur, hauteur));
                return;
            }

            DessinCarte.Fond(new Rect(0, 0, largeur, hauteur), Theme.Noir);
            DessinCarte.Fond(new Rect(0, 0, largeur, 4), Theme.Orange);
            GUILayout.BeginArea(new Rect(8, 8, largeur - 16, hauteur - 16));
            DessinerEnTete();
            defilement = GUILayout.BeginScrollView(defilement, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
            PageWeb.DebutZone(largeur, hauteur, new Vector2(8, 8), defilement);
            // Largeur imposée : un texte trop long passe à la ligne au lieu de sortir de l'écran.
            GUILayout.BeginVertical(GUILayout.Width(LargeurPage));

            if (pilote == null) DessinerPreparation();
            else if (onglet == 1) DessinerJoueurs();
            else if (onglet == 2) DessinerJournal();
            else if (!pilote.DistributionTerminee) DessinerDistribution();
            else DessinerDeroule();

            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            PageWeb.FinZone();
            if (Event.current.type == EventType.Repaint) DessinerFondu(GUILayoutUtility.GetLastRect());
            if (pilote == null) DessinerLancement();
            GUILayout.EndArea();
        }

        /// <summary>Largeur du contenu qui défile : l'écran, moins les marges et la barre de défilement.</summary>
        float LargeurPage => Screen.width / zoom - 16 - 18 - retrait;

        /// <summary>Le nouveau contenu s'éclaire en un instant quand on change d'onglet ou d'étape.</summary>
        void DessinerFondu(Rect zone)
        {
            if (Event.current.type != EventType.Repaint) return;
            object moment = pilote == null ? (object)ongletPreparation : (onglet, pilote.DistributionTerminee, pilote.Phase,
                pilote.EtapeCourante?.Role.Id, pilote.CarteAMontrer?.Id, pilote.InfoAMontrer, pilote.EtapeDuJour, pilote.SecondeQuestion);
            if (!moment.Equals(momentAffiche))
            {
                momentAffiche = moment;
                defilement = Vector2.zero; // une nouvelle étape se lit depuis le haut
                debutFondu = Time.realtimeSinceStartup;
            }
            if (allerAuxJoueurs)
            {
                allerAuxJoueurs = false;
                defilement.y = hautDesJoueurs;
            }
            float reste = 1 - (Time.realtimeSinceStartup - debutFondu) / DureeFondu;
            if (reste > 0) DessinCarte.Fond(zone, new Color(Theme.Noir.r, Theme.Noir.g, Theme.Noir.b, 0.75f * reste));
        }

        void PreparerStyles()
        {
            if (peau != null) return;
            // Mêmes couleurs que les autres écrans, en plus grand : le MJ lit et touche sans arrêt.
            peau = Instantiate(GUI.skin);
            peau.hideFlags = HideFlags.HideAndDontSave;
            peau.label.fontSize = peau.box.fontSize = peau.textField.fontSize = 22;
            peau.button.fontSize = 22;
            peau.button.padding = new RectOffset(8, 8, 9, 9);
            peau.button.margin = new RectOffset(3, 3, 4, 4);
            peau.textField.fixedHeight = 52;

            principal = new GUIStyle(Theme.Principal) { fontSize = 24, padding = new RectOffset(8, 8, 9, 9) };
            signe = new GUIStyle(principal) { fontSize = 38, padding = new RectOffset(0, 0, 0, 4) };
            titre = new GUIStyle(peau.label) { font = Theme.PoliceTitre, fontSize = 31 };
            Theme.Couleur(titre, Theme.Ocre);
            sousTitre = new GUIStyle(peau.label) { font = Theme.PoliceTitre, fontSize = 26 };
            Theme.Couleur(sousTitre, Theme.Orange);
            petit = new GUIStyle(peau.label) { fontSize = 19 };
            voix = new GUIStyle(peau.label) { fontSize = 25 };
            silence = new GUIStyle(peau.label) { font = Theme.PoliceItalique, fontSize = 21 };
            Theme.Couleur(silence, Theme.Ocre);
            erreur = new GUIStyle(peau.box) { wordWrap = true, alignment = TextAnchor.MiddleLeft };
            Theme.Couleur(erreur, new Color(1f, 0.6f, 0.45f));
            encadre = new GUIStyle(peau.box) { wordWrap = true, alignment = TextAnchor.MiddleLeft };
        }

        /// <summary>Hauteur d'un bouton facile à toucher ; il grandit si son texte passe à la ligne.</summary>
        static GUILayoutOption Haut => GUILayout.MinHeight(56);

        bool Bouton(string texte) => GUILayout.Button(texte, Haut);

        bool BoutonPrincipal(string texte) => GUILayout.Button(texte, principal, GUILayout.MinHeight(66));

        void DessinerEnTete()
        {
            const float menu = 84;
            var ligne = GUILayoutUtility.GetRect(10, 50, GUILayout.ExpandWidth(true));
            DessinCarte.Titre(new Rect(ligne.x, ligne.y, ligne.width - menu - 8, ligne.height), TitreDuMoment(), 34, Theme.Ocre);
            if (GUI.Button(new Rect(ligne.xMax - menu, ligne.y, menu, ligne.height), "Menu")) menuOuvert = true;

            if (pilote == null)
            {
                int avant = ongletPreparation;
                ongletPreparation = Onglets(ongletPreparation, $"Joueurs ({preparation.Pseudos.Count})", "Cartes", "Options");
                if (ongletPreparation != avant) defilement = Vector2.zero;
                return;
            }

            int ancien = onglet;
            onglet = Onglets(onglet, "Déroulé", "Joueurs", "Journal");
            if (onglet != ancien) defilement = Vector2.zero;
            DessinerAlertesReseau();

            if (pilote.Erreur != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(pilote.Erreur, erreur);
                if (GUILayout.Button("OK", GUILayout.Width(60))) pilote.EffacerErreur();
                GUILayout.EndHorizontal();
            }
        }

        // ==================================================================
        // Fenêtres ouvertes par-dessus la page

        static void Voile(float largeur, float hauteur) =>
            DessinCarte.Fond(new Rect(0, 0, largeur, hauteur), new Color(0, 0, 0, 0.75f));

        /// <summary>Le détail d'un rôle, ouvert par (i) ou en touchant l'image d'une carte.</summary>
        void DessinerDetail(float largeur, float hauteur)
        {
            var c = carteDetaillee;
            Voile(largeur, hauteur);
            float l = Mathf.Min(largeur - 32, 420), h = Mathf.Min(hauteur - 32, 520);
            var f = new Rect((largeur - l) / 2, (hauteur - h) / 2, l, h);
            DessinCarte.Fond(f, Theme.Noir);
            DessinCarte.Fond(new Rect(f.x + 3, f.y + 3, l - 6, h - 6), Theme.Creme);
            bool pouvoir = c.Type == TypeCarte.Pouvoir;
            var bandeau = new Rect(f.x + 3, f.y + 3, l - 6, 36);
            DessinCarte.Fond(bandeau, pouvoir ? Theme.Vert : Theme.Rouge);
            DessinCarte.Texte(bandeau, pouvoir ? "POUVOIR" : "RACE", 21, Theme.Creme, true);
            float x = f.x + 16, large = l - 32, y = bandeau.yMax;
            var image = new Rect(f.x + 3, y, l - 6, h * 0.36f);
            DessinCarte.Fond(image, Theme.Noir);
            DessinCarte.Image(image, c.Id);
            y = image.yMax + 6;
            DessinCarte.Titre(new Rect(x, y, large, 46), c.Nom, 38, Theme.Noir);
            y += 48;
            DessinCarte.Texte(new Rect(x, y, large, 28), (pouvoir ? "" : $"Camp : {NomCamp(c.Camp)}  –  ") + Reveil(c), 19, Theme.Rouge, true);
            y += 30;
            const float bouton = 58;
            DessinCarte.Texte(new Rect(x, y, large, f.yMax - bouton - 22 - y), c.Texte, 23, Theme.Noir);
            bool fermer = GUI.Button(new Rect(x, f.yMax - bouton - 14, large, bouton), "Fermer", principal);
            // Toucher à côté ferme aussi.
            fermer |= Event.current.type == EventType.MouseUp && !f.Contains(Event.current.mousePosition);
            if (fermer) carteDetaillee = null;
        }

        static string Reveil(DefinitionCarte c) =>
            c.OrdreNuitsSuivantes.HasValue ? "Se réveille chaque nuit"
            : c.OrdrePremiereNuit.HasValue ? "Se réveille la 1re nuit"
            : "Ne se réveille pas";

        void DessinerMenu(float largeur, float hauteur)
        {
            Voile(largeur, hauteur);
            const float ligne = 62, ecart = 12;
            float l = Mathf.Min(largeur - 32, 420);
            float h = (pilote != null ? 5 : 4) * (ligne + ecart) + 74;
            var f = new Rect((largeur - l) / 2, Mathf.Max(8, (hauteur - h) / 2), l, h);
            DessinCarte.Fond(f, Theme.Orange);
            DessinCarte.Fond(new Rect(f.x + 3, f.y + 3, l - 6, h - 6), Theme.Noir);
            float x = f.x + 16, large = l - 32, y = f.y + 10;
            DessinCarte.Titre(new Rect(x, y, large, 44), "Menu", 34, Theme.Ocre);
            y += 50;

            float moitie = (large - ecart) / 2;
            if (GUI.Button(new Rect(x, y, moitie, ligne), "A−  Plus petit")) ChangerTaille(-0.1f);
            if (GUI.Button(new Rect(x + moitie + ecart, y, moitie, ligne), "A+  Plus grand")) ChangerTaille(+0.1f);
            y += ligne + ecart;
            // La partie et la salle continuent : le MJ les retrouve depuis l'accueil.
            if (GUI.Button(new Rect(x, y, large, ligne), "Retour à l'accueil (Joueur ou MJ)")) RevenirALAccueil();
            y += ligne;
            DessinCarte.Texte(new Rect(x, y, large, ligne), EnCours
                ? "Ta partie est gardée et les joueurs restent connectés."
                : "Tes réglages sont gardés.", 19, Theme.Creme);
            y += ligne + ecart;
            if (pilote != null)
            {
                if (GUI.Button(new Rect(x, y, large, ligne), "Nouvelle partie…"))
                {
                    menuOuvert = false;
                    onglet = 1;
                    confirmerNouvellePartie = true;
                    defilement = Vector2.zero;
                }
                y += ligne + ecart;
            }
            if (GUI.Button(new Rect(x, y, large, ligne), "Fermer", principal)) menuOuvert = false;
        }

        void ChangerTaille(float pas)
        {
            taille = Mathf.Clamp(taille + pas, 0.6f, 1.6f);
            PlayerPrefs.SetFloat(CleTaille, taille);
        }

        void RevenirALAccueil()
        {
            menuOuvert = false;
            PageWeb.ChampsCaches = false;
            var accueil = GetComponent<EcranAccueil>();
            if (accueil == null) accueil = gameObject.AddComponent<EcranAccueil>();
            accueil.enabled = true;
            enabled = false;
        }

        /// <summary>
        /// La navigation entre les pages : des intercalaires sur une bande rouge, celui de la page ouverte
        /// se fondant dans la page. Rien à voir avec les boutons brun et ocre qui désignent un joueur.
        /// </summary>
        static int Onglets(int actuel, params string[] noms)
        {
            const float hauteur = 56, trait = 5;
            var bande = GUILayoutUtility.GetRect(10, hauteur + 8, GUILayout.ExpandWidth(true));
            bande = new Rect(bande.x, bande.y + 4, bande.width, hauteur);
            DessinCarte.Fond(bande, Theme.Rouge);
            float l = bande.width / noms.Length;
            for (int i = 0; i < noms.Length; i++)
            {
                var zone = new Rect(bande.x + i * l, bande.y, l, hauteur);
                bool ouvert = i == actuel;
                if (ouvert)
                {
                    DessinCarte.Fond(new Rect(zone.x + 4, zone.y + 4, l - 8, hauteur - 4), Theme.Noir);
                    DessinCarte.Fond(new Rect(zone.x + 4, zone.y + 4, l - 8, trait), Theme.Orange);
                }
                else if (i > 0 && i - 1 != actuel) DessinCarte.Fond(new Rect(zone.x, zone.y + 14, 2, hauteur - 28), Theme.Creme);
                DessinCarte.Titre(new Rect(zone.x + 7, zone.y + trait, l - 14, hauteur - trait), noms[i], 28, ouvert ? Theme.Orange : Theme.Creme);
                if (GUI.Button(zone, GUIContent.none, GUIStyle.none)) actuel = i;
            }
            return actuel;
        }

        string TitreDuMoment()
        {
            if (pilote == null) return "Préparer la partie";
            var p = pilote.Partie;
            switch (pilote.Phase)
            {
                case Phase.Nuit: return $"Nuit {p.NumeroNuit}";
                case Phase.Aube: return $"Réveil {p.NumeroNuit}";
                case Phase.Jour: return $"Jour {p.NumeroNuit}";
                default: return "Fin de la partie";
            }
        }

        // ==================================================================
        // Salle en ligne

        /// <summary>Le code à donner aux joueurs, et qui est connecté.</summary>
        void DessinerSalle()
        {
            Section("Salle en ligne");
            if (salleMJ.Erreur != null) GUILayout.Label(salleMJ.Erreur, erreur);
            if (salleMJ.Detail != null) GUILayout.Label(salleMJ.Detail, petit);

            if (salleMJ.EnCours) { GUILayout.Label(salleMJ.Etape); return; }
            if (!salleMJ.Ouverte && salleMJ.Code != null)
            {
                GUILayout.Label($"La salle {salleMJ.Code} est fermée. Elle garde le même code : les joueurs reviendront à leur place.", petit);
                if (BoutonPrincipal("Rouvrir la salle")) salleMJ.Ouvrir();
            }
            else if (!salleMJ.Ouverte)
            {
                GUILayout.Label("Facultatif : les joueurs rejoignent la partie depuis leur téléphone.", petit);
                if (BoutonPrincipal("Ouvrir la salle")) salleMJ.Ouvrir();
            }
            else
            {
                DessinerCode();
                DessinerCodeSecret();
                if (salleMJ.RelaisInjoignable)
                    GUILayout.Label("Les joueurs ne peuvent pas entrer : cet appareil n'atteint pas le relais de Unity. " +
                                    "Un pare-feu ou le réseau le bloque peut-être. Essaie un autre réseau, par exemple un partage de connexion.", erreur);
                else GUILayout.Label(salleMJ.RelaisJoint ? "Relais Unity : connecté" : "Relais Unity : connexion…", petit);
            }

            foreach (var j in salleMJ.Salle.Joueurs)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{j.Pseudo} : {(j.EstConnecte ? "connecté" : "déconnecté")}");
                if (!j.EstConnecte && salleMJ.Ouverte)
                {
                    if (j.RepriseAutorisee) GUILayout.Label("peut revenir d'un autre téléphone", petit);
                    else if (GUILayout.Button("Autre téléphone", GUILayout.Width(150))) salleMJ.Salle.AutoriserReprise(j);
                }
                GUILayout.EndHorizontal();
            }

            if (salleMJ.Ouverte && GUILayout.Button("Fermer la salle")) salleMJ.Fermer();
        }

        /// <summary>Le code de la salle, avec un bouton pour le copier juste à côté.</summary>
        void DessinerCode()
        {
            GUILayout.Label(Time.realtimeSinceStartup >= finMessageCopie ? "Code à donner aux joueurs :"
                : codeCopie ? "Code copié !" : "Copie refusée par le navigateur : dicte le code.");
            const float cote = 60;
            var ligne = GUILayoutUtility.GetRect(10, 76, GUILayout.ExpandWidth(true));
            var style = new GUIStyle(titre) { fontSize = 58, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            GUI.Label(ligne, salleMJ.Code, style);
            float bord = ligne.center.x + style.CalcSize(new GUIContent(salleMJ.Code)).x / 2 + 6;
            var bouton = new Rect(Mathf.Min(bord, ligne.xMax - cote), ligne.center.y - cote / 2, cote, cote);
            GUI.DrawTexture(new Rect(bouton.x + 14, bouton.y + 12, 32, 36), Theme.Copier, ScaleMode.ScaleToFit);
            var copie = PageWeb.Copier("Copier le code", salleMJ.Code, bouton);
            if (copie == null) return;
            codeCopie = copie.Value;
            finMessageCopie = Time.realtimeSinceStartup + 2.5f;
        }

        /// <summary>Pendant la partie : une ligne visible seulement s'il manque quelqu'un.</summary>
        void DessinerAlertesReseau()
        {
            if (salleMJ.Erreur != null) GUILayout.Label(salleMJ.Erreur + " (onglet Joueurs)", erreur);
            if (salleMJ.RetourEnCours) GUILayout.Label(salleMJ.Etape, erreur);
            if (!salleMJ.Ouverte) return;
            var absents = salleMJ.Salle.Joueurs.Where(j => !j.EstConnecte).Select(j => j.Pseudo).ToList();
            if (absents.Count > 0) GUILayout.Label("Déconnectés : " + string.Join(", ", absents), petit);
        }

        // ==================================================================
        // Préparation

        void DessinerPreparation()
        {
            if (ongletPreparation == 0) DessinerPlaces();
            else if (ongletPreparation == 1) DessinerChoixDesCartes();
            else DessinerOptions();
        }

        /// <summary>Toujours visible en bas : ce qui manque, ou le bouton pour commencer.</summary>
        void DessinerLancement()
        {
            var problemes = preparation.Problemes();
            if (problemes.Count > 0)
            {
                GUILayout.Label(problemes[0] + (problemes.Count > 1 ? $" (et {problemes.Count - 1} autre{(problemes.Count > 2 ? "s" : "")} point{(problemes.Count > 2 ? "s" : "")} à régler)" : ""), erreur);
                return;
            }
            foreach (var avertissement in preparation.Avertissements()) GUILayout.Label("Attention : " + avertissement, encadre);
            if (BoutonPrincipal("Distribuer et commencer")) ordreAVerifier = true;
        }

        /// <summary>
        /// Avant de distribuer, l'ordre des places : l'ours, le Renard et le Chevalier en dépendent, et il ne se change plus
        /// ensuite.
        /// </summary>
        void DessinerVerificationDeLOrdre(float largeur, float hauteur)
        {
            Voile(largeur, hauteur);
            const float bouton = 62, ecart = 10, titreH = 44, texteH = 78;
            var noms = preparation.Pseudos;
            int colonnes = noms.Count > 9 ? 2 : 1, lignes = (noms.Count + colonnes - 1) / colonnes;
            float l = Mathf.Min(largeur - 24, 420), fixe = titreH + texteH + 2 * bouton + 4 * ecart + 16;
            float ligne = Mathf.Min(32, (hauteur - 16 - fixe) / lignes), h = fixe + lignes * ligne;
            var f = new Rect((largeur - l) / 2, (hauteur - h) / 2, l, h);
            DessinCarte.Fond(f, Theme.Orange);
            DessinCarte.Fond(new Rect(f.x + 3, f.y + 3, l - 6, h - 6), Theme.Noir);
            float x = f.x + 16, large = l - 32, y = f.y + 8;
            DessinCarte.Titre(new Rect(x, y, large, titreH), "Vérifie l'ordre des joueurs", 32, Theme.Ocre);
            y += titreH;
            DessinCarte.Texte(new Rect(x, y, large, texteH), "Ils doivent être assis dans cet ordre, dans le sens des aiguilles d'une montre. Il ne pourra plus changer ensuite.", 19, Theme.Creme);
            y += texteH + ecart;
            for (int i = 0; i < noms.Count; i++)
                DessinCarte.Texte(new Rect(x + i / lignes * large / colonnes, y + i % lignes * ligne, large / colonnes - 4, ligne),
                    $"{i + 1}. {noms[i]}", Mathf.Min(23, (int)(ligne * 0.72f)), Theme.Creme);
            y += lignes * ligne + ecart;
            if (GUI.Button(new Rect(x, y, large, bouton), "Modifier l'ordre"))
            {
                ordreAVerifier = false;
                ongletPreparation = 0;
                allerAuxJoueurs = true;
            }
            y += bouton + ecart;
            if (!GUI.Button(new Rect(x, y, large, bouton), "Valider et distribuer", principal)) return;
            ordreAVerifier = false;
            // Un joueur a pu entrer pendant que la fenêtre était ouverte.
            if (preparation.PeutLancer) Distribuer();
        }

        void Distribuer()
        {
            pilote = new PiloteMJ(preparation.Creer(new System.Random()));
            salleMJ.Salle.LancerPartie();
            onglet = 0;
            defilement = Vector2.zero;
        }

        void DessinerPlaces()
        {
            var p = preparation;
            DessinerSalle();
            Section("Joueurs");
            if (Event.current.type == EventType.Repaint) hautDesJoueurs = GUILayoutUtility.GetLastRect().y;
            GUILayout.Label("Dans l'ordre où ils sont assis, dans le sens des aiguilles d'une montre (vu du dessus).", petit);
            int deplacer = -1, sens = 0, retirer = -1;
            for (int i = 0; i < p.Pseudos.Count; i++)
            {
                GUILayout.BeginHorizontal(peau.box);
                GUILayout.Label($"{i + 1}. {p.Pseudos[i]}", GUILayout.MinHeight(48));
                GUI.enabled = i > 0;
                if (GUILayout.Button("Haut", GUILayout.Width(58), GUILayout.Height(48))) (deplacer, sens) = (i, -1);
                GUI.enabled = i < p.Pseudos.Count - 1;
                if (GUILayout.Button("Bas", GUILayout.Width(50), GUILayout.Height(48))) (deplacer, sens) = (i, +1);
                GUI.enabled = true;
                if (GUILayout.Button("×", GUILayout.Width(44), GUILayout.Height(48))) retirer = i;
                GUILayout.EndHorizontal();
            }
            if (deplacer >= 0) p.DeplacerJoueur(deplacer, sens);
            if (retirer >= 0) salleMJ.Retirer(p.Pseudos[retirer]);

            GUILayout.BeginHorizontal();
            nouveauPseudo = PageWeb.Champ("Nouveau joueur", nouveauPseudo, 20, GUI.skin.textField);
            bool entree = Event.current.type == EventType.KeyDown &&
                          (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            if (GUILayout.Button("Ajouter", GUILayout.Width(100), GUILayout.Height(52)) || (entree && nouveauPseudo.Trim().Length > 0))
            {
                p.AjouterJoueur(nouveauPseudo);
                nouveauPseudo = "";
            }
            GUILayout.EndHorizontal();
        }

        void DessinerChoixDesCartes()
        {
            var p = preparation;
            if (choixDuVoleurOuvert && p.AvecVoleur) { DessinerCartesDuVoleur(); return; }
            choixDuVoleurOuvert = false;
            // Dès le choix des cartes ; quand tout est prêt, le bas de l'écran le redit.
            if (p.AvertissementInfecte != null && !p.PeutLancer) GUILayout.Label("Attention : " + p.AvertissementInfecte, encadre);
            if (p.AvertissementLoupBlanc != null && !p.PeutLancer) GUILayout.Label("Attention : " + p.AvertissementLoupBlanc, encadre);
            int v = Grille(p.Variante == Variante.CBEA ? 0 : 1, new[] { "Version\nDouble Cartes", "Classique\nune carte" }, 2);
            p.Variante = v == 0 ? Variante.CBEA : Variante.Classique;

            GUI.enabled = p.NombreCartes > 0;
            if (Bouton("Réinitialiser")) p.ReinitialiserCartes();
            GUI.enabled = true;
            int n = p.Pseudos.Count;
            if (p.Variante == Variante.CBEA) DessinerPartiesPretes(n);

            void Total(string nom, int choisies, bool saufVoleur)
            {
                Section($"{nom} : {choisies}, au moins {n}");
                var tirage = PreparationPartie.TexteDuTirage(choisies, n);
                if (tirage != null) GUILayout.Label((nom != "Pouvoirs" ? "Toujours au moins un loup : " : "") + tirage, petit);
                if (saufVoleur && p.AvecVoleur) GUILayout.Label("Sans compter les 2 cartes mises de côté pour le Voleur.", petit);
            }
            if (p.Variante == Variante.CBEA)
            {
                Total("Races", p.NombreRaces, false);
                TuilesParCamp();
                Total("Pouvoirs", p.NombrePouvoirs, true);
                TuilesDeCartes(p.Pouvoirs);
            }
            else
            {
                Total("Cartes", p.NombreCartes, true);
                TuilesParCamp();
            }

            if (!p.AvecVoleur) return;
            Section(TitreCartesDuVoleur);
            foreach (var carte in p.CartesDuVoleur.ToList())
            {
                GUILayout.BeginHorizontal(peau.box);
                Vignette(carte, 56);
                GUILayout.Label(carte.Nom, GUILayout.MinHeight(56));
                if (GUILayout.Button("×", GUILayout.Width(52), GUILayout.Height(56))) p.RendreDuVoleur(carte);
                GUILayout.EndHorizontal();
            }
            if (p.CartesDuVoleur.Count() < PreparationPartie.NombreCartesDuVoleur && BoutonPrincipal("Choisir les cartes du Voleur"))
            {
                choixDuVoleurOuvert = true;
                defilementDesCartes = defilement;
                defilement = Vector2.zero;
            }
        }

        /// <summary>Des cartes équilibrées en une touche, que le MJ peut ensuite changer une par une.</summary>
        void DessinerPartiesPretes(int joueurs)
        {
            var pretes = PartiePrete.Pour(joueurs);
            if (pretes.Count == 0)
            {
                GUILayout.Label($"Des parties toutes prêtes existent de {PartiePrete.JoueursMin} à {PartiePrete.JoueursMax} joueurs (actuellement {joueurs}).", petit);
                return;
            }
            Section($"Parties prêtes à {joueurs} joueurs");
            int avant = pretes.ToList().FindIndex(x => x.EstChoisie(preparation));
            int apres = Grille(avant, pretes.Select(x => x.Nom).ToArray(), pretes.Count);
            if (apres != avant && apres >= 0) pretes[apres].Choisir(preparation);
            GUILayout.Label(avant >= 0 ? pretes[avant].Texte + " Tu peux changer les cartes ci-dessous."
                : "Touche une partie pour choisir ses cartes. Tu pourras ensuite les changer.", petit);
        }

        string TitreCartesDuVoleur =>
            $"Cartes du Voleur : {preparation.CartesDuVoleur.Count()} sur {PreparationPartie.NombreCartesDuVoleur}";

        /// <summary>Les mêmes tuiles que pour choisir les cartes, mais « + » met la carte de côté pour le Voleur.</summary>
        void DessinerCartesDuVoleur()
        {
            Section(TitreCartesDuVoleur);
            GUILayout.Label("Une carte mise de côté n'est pas distribuée. Si tu l'avais déjà choisie, elle est retirée des cartes principales.", petit);
            bool fini = BoutonPrincipal("Terminé");
            if (preparation.Variante == Variante.Classique) TuilesParCamp(true);
            else TuilesDeCartes(preparation.Pouvoirs, true);
            // Redit en bas une fois les 2 cartes choisies, pour ne pas avoir à remonter.
            if (preparation.CartesDuVoleur.Count() == PreparationPartie.NombreCartesDuVoleur) fini |= BoutonPrincipal("Terminé");
            if (!fini) return;
            choixDuVoleurOuvert = false;
            defilement = defilementDesCartes;
        }

        void DessinerOptions()
        {
            var o = preparation.Options;
            Section("Vote");
            o.ModeVote = Grille(o.ModeVote == ModeVote.Physique ? 0 : 1, new[] { "Vote physique", "Vote dans l'application" }, 2) == 0
                ? ModeVote.Physique : ModeVote.DansApplication;
            if (o.ModeVote == ModeVote.DansApplication)
            {
                GUILayout.Label("Chaque joueur vote en secret sur son téléphone. Tu saisis le bulletin de ceux qui n'en ont pas.", petit);
                Section("Abstention");
                o.AbstentionPermise = Grille(o.AbstentionPermise ? 0 : 1, new[] { "Permise", "Interdite" }, 2) == 0;
                Section("Nombre de voix");
                o.VoixVisibles = Grille(o.VoixVisibles ? 1 : 0, new[] { "Visible par le MJ seul", "Montré aux joueurs" }, 2) == 1;
            }
            Section("Capitaine");
            GUILayout.Label("Le village élit un Capitaine après la première nuit, avant le premier vote. En cas d'égalité à un vote, c'est lui qui tranche.", petit);

            GUILayout.Space(28);
            GUILayout.Label("Pour tester l'application :", petit);
            if (Bouton("Remplir avec une partie d'essai (8 joueurs)")) RemplirPartieDEssai();
        }

        void TuilesParCamp(bool pourLeVoleur = false)
        {
            foreach (var (nom, cartes) in preparation.CartesParCamp())
            {
                GUILayout.Label(nom, sousTitre);
                TuilesDeCartes(cartes, pourLeVoleur);
            }
        }

        /// <summary>
        /// Trois cartes par ligne, pour en voir le plus possible : l'image avec un (i), qui ouvre le détail
        /// du rôle, puis le nom et − quantité +. Pour le Voleur, la quantité est celle des cartes de côté.
        /// </summary>
        void TuilesDeCartes(List<DefinitionCarte> cartes, bool pourLeVoleur = false)
        {
            const int colonnes = 3;
            const float ecart = 6, image = 62, nom = 26, bouton = 44, bord = 3, chiffre = 24;
            if (pourLeVoleur) cartes = cartes.Where(preparation.ConvientAuVoleur).ToList();
            float hauteur = image + nom + bouton + 2 * bord + 2;
            for (int i = 0; i < cartes.Count; i += colonnes)
            {
                var ligne = GUILayoutUtility.GetRect(10, hauteur + ecart, GUILayout.ExpandWidth(true));
                float l = (ligne.width - (colonnes - 1) * ecart) / colonnes;
                for (int k = i; k < Mathf.Min(i + colonnes, cartes.Count); k++)
                {
                    var carte = cartes[k];
                    int deCote = preparation.QuantiteDeCote(carte);
                    int n = pourLeVoleur ? deCote : preparation.Quantite(carte);
                    var t = new Rect(ligne.x + (k - i) * (l + ecart), ligne.y, l, hauteur);
                    // Les cartes choisies ressortent : bord orange et image éclairée.
                    DessinCarte.Fond(t, n > 0 ? Theme.Orange : Theme.Brun);
                    DessinCarte.Fond(new Rect(t.x + bord, t.y + bord, l - 2 * bord, hauteur - 2 * bord), Theme.Noir);
                    var dessin = new Rect(t.x + bord, t.y + bord, l - 2 * bord, image);
                    DessinCarte.Image(dessin, carte.Id);
                    if (n == 0) DessinCarte.Fond(dessin, new Color(0, 0, 0, 0.5f));
                    if (deCote > 0 && !pourLeVoleur)
                    {
                        var marque = new Rect(dessin.x, dessin.yMax - 24, dessin.width, 24);
                        DessinCarte.Fond(marque, Theme.Rouge);
                        DessinCarte.Texte(marque, deCote > 1 ? $"Voleur : {deCote}" : "Voleur", 17, Theme.Creme, true);
                    }
                    var info = new Rect(dessin.xMax - 28, dessin.y + 3, 25, 25);
                    GUI.DrawTexture(info, Theme.Rond);
                    DessinCarte.Texte(info, "i", 19, Theme.Noir, true);
                    if (GUI.Button(dessin, GUIContent.none, GUIStyle.none)) carteDetaillee = carte;
                    DessinCarte.Titre(new Rect(t.x + 5, dessin.yMax, l - 10, nom), carte.Nom, 21, n > 0 ? Theme.Creme : Theme.Ocre);

                    float y = dessin.yMax + nom, x = t.x + bord + 1, b = (l - 2 * bord - 2 - chiffre) / 2;
                    DessinCarte.Texte(new Rect(x + b, y, chiffre, bouton), n.ToString(), 26, Theme.Creme, true);
                    GUI.enabled = n > 0;
                    if (GUI.Button(new Rect(x, y, b, bouton), "−", signe))
                    {
                        if (pourLeVoleur) preparation.RendreDuVoleur(carte);
                        else preparation.ChangerQuantite(carte, -1);
                    }
                    GUI.enabled = pourLeVoleur ? preparation.PeutMettreDeCote(carte) : n < preparation.MaximumRestant(carte);
                    if (GUI.Button(new Rect(x + b + chiffre, y, b, bouton), "+", signe))
                    {
                        if (pourLeVoleur) preparation.MettreDeCote(carte);
                        else preparation.ChangerQuantite(carte, +1);
                    }
                    GUI.enabled = true;
                }
            }
        }

        /// <summary>L'image d'une carte ; la toucher ouvre son détail.</summary>
        void Vignette(DefinitionCarte carte, float cote, bool perdue = false)
        {
            DessinCarte.Vignette(carte, cote, perdue);
            if (GUI.Button(GUILayoutUtility.GetLastRect(), GUIContent.none, GUIStyle.none)) carteDetaillee = carte;
        }

        /// <summary>Remplit la préparation pour tester vite (pas une composition conseillée).</summary>
        void RemplirPartieDEssai()
        {
            var variante = preparation.Variante;
            preparation = new PreparationPartie { Variante = variante, Options = preparation.Options };
            foreach (var n in new[] { "Alice", "Bruno", "Chloé", "David", "Emma", "Farid", "Gaëlle", "Hugo" })
                preparation.AjouterJoueur(n);
            var c = CatalogueCartes.Toutes.ToDictionary(x => x.Id);
            preparation.ChangerQuantite(c[IdsCartes.LoupGarou], 2);
            if (variante == Variante.CBEA)
            {
                preparation.ChangerQuantite(c[IdsCartes.Villageois], 2);
                preparation.ChangerQuantite(c[IdsCartes.Soeur], 2);
                preparation.ChangerQuantite(c[IdsCartes.Ange], 1);
                preparation.ChangerQuantite(c[IdsCartes.EnfantSauvage], 1);
                foreach (var id in new[] { IdsCartes.Sorciere, IdsCartes.Gourgandine, IdsCartes.Salvateur, IdsCartes.Voyante,
                             IdsCartes.Chasseur, IdsCartes.Corbeau, IdsCartes.IdiotDuVillage, IdsCartes.MontreurOurs,
                             IdsCartes.Cupidon, IdsCartes.JugeBegue })
                    preparation.ChangerQuantite(c[id], 1);
            }
            else
            {
                preparation.ChangerQuantite(c[IdsCartes.Villageois], 2);
                foreach (var id in new[] { IdsCartes.Voyante, IdsCartes.Sorciere, IdsCartes.Chasseur, IdsCartes.Cupidon })
                    preparation.ChangerQuantite(c[id], 1);
            }
            // Les joueurs déjà dans la salle prennent les premières places ; il en reste 8 en tout
            // (ou plus, si la salle en compte davantage).
            salleMJ.Salle.ChangerPreparation(preparation);
            int total = Mathf.Max(8, salleMJ.Salle.Joueurs.Count);
            while (preparation.Pseudos.Count > total) preparation.RetirerJoueur(preparation.Pseudos.Count - 1);
        }

        // ==================================================================
        // Distribution

        void DessinerDistribution()
        {
            Section("Distribution des cartes");
            DessinerCodeSecret();
            var avecTelephone = salleMJ.Salle.Joueurs.Where(j => j.EstConnecte).Select(j => j.Pseudo).ToList();
            var sansTelephone = pilote.Partie.Joueurs.Select(j => j.Pseudo).Except(avecTelephone).ToList();
            if (avecTelephone.Count > 0)
                GUILayout.Label("Voient leurs cartes sur leur téléphone : " + string.Join(", ", avecTelephone) + ". Attends que chacun les ait regardées.");
            if (sansTelephone.Count > 0)
                GUILayout.Label("Montre leurs cartes, en secret, à : " + string.Join(", ", sansTelephone) + ".");
            GUILayout.Label("Les cartes restent visibles dans l'onglet Joueurs.", petit);
            var connu = pilote.Partie.JoueurAvecCarte(IdsCartes.VillageoisVillageois);
            if (connu != null) GUILayout.Label($"Annonce à tous : {connu} est Villageois-villageois. Les téléphones l'affichent aussi.", encadre);
            foreach (var j in pilote.Partie.Joueurs)
            {
                GUILayout.BeginHorizontal(peau.box);
                foreach (var c in j.Cartes.OrderBy(c => c.Definition.Type)) Vignette(c.Definition, 60);
                GUILayout.Label($"{j.Place + 1}. {j.Pseudo}\n{NomsDesCartes(j)}");
                GUILayout.EndHorizontal();
            }
            DessinerCartesNonDistribuees();
            GUILayout.Space(8);
            if (BoutonPrincipal("Le village s'endort : première nuit"))
                pilote.TerminerDistribution();
            BoutonNouvellePartie();
        }

        // ==================================================================
        // Déroulé

        void DessinerDeroule()
        {
            switch (pilote.Phase)
            {
                case Phase.Nuit: DessinerNuit(); break;
                case Phase.Aube: DessinerAube(); break;
                case Phase.Jour: DessinerJour(); break;
                default: DessinerFin(); break;
            }
            DessinerAnnuler();
        }

        /// <summary>Jamais un « ? » ou un « : » seul au début d'une ligne.</summary>
        static string Insecable(string texte) => texte.Replace(" ?", "\u00a0?").Replace(" :", "\u00a0:");

        /// <summary>Ce que le MJ lit à voix haute, en normal, et ce qu'il fait sans le dire, en italique.</summary>
        void DessinerTextes(EtapeReveil e)
        {
            GUILayout.BeginVertical(GUI.skin.box);
            foreach (var ligne in pilote.TextesDe(e)) GUILayout.Label(Insecable(ligne.Texte), ligne.VoixHaute ? voix : silence);
            GUILayout.EndVertical();
        }

        void DessinerNuit()
        {
            var e = pilote.EtapeCourante;
            if (e == null)
            {
                DessinerTextes(null);
                DessinerEffetsDeLaNuit();
                if (BoutonPrincipal("Calculer le réveil du village") && pilote.CalculerAube())
                    pertesAube = new PertesDuReveil(pilote.Partie, pilote.AubeProposee.PerdentUneCarte);
                return;
            }

            string idEtape = e.Role.Id + (pilote.SecondeQuestion ? "-2" : "");
            if (idEtapeDuChoix != idEtape)
            {
                idEtapeDuChoix = idEtape;
                choix = new ChoixEtape();
            }

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            Vignette(e.Role, 112);
            GUILayout.Label(e.Role.Nom + (e.Bloque ? " (bloqué)" : ""), new GUIStyle(titre) { fontSize = 38, alignment = TextAnchor.MiddleLeft },
                GUILayout.MinHeight(112));
            GUILayout.EndHorizontal();
            DessinerTextes(e);

            if (pilote.InfoAMontrer != null)
            {
                GUILayout.Label(pilote.InfoAMontrer, new GUIStyle(silence) { fontSize = 28 });
                if (pilote.ReponseAuRenard != null)
                    GUILayout.Label(ATelephone(e)
                        ? "La réponse s'affiche sur son téléphone. Laisse-lui le temps de la lire, puis touche « Suivant » : elle disparaîtra."
                        : "Son téléphone n'est pas connecté : fais oui ou non de la tête.", silence);
                if (BoutonPrincipal("Suivant")) pilote.Continuer();
            }
            else if (e.Role.Id == IdsCartes.Fossoyeur) DessinerFossoyeur(e);
            else
            {
                switch (PiloteMJ.Saisie(e))
                {
                    case TypeSaisie.UnJoueur:
                        choix.Joueur1 = ChoisirJoueur(choix.Joueur1, pilote.Candidats(e));
                        BoutonsValiderOuPasser();
                        break;
                    case TypeSaisie.DeuxJoueurs:
                        GUILayout.Label("Premier amoureux :");
                        choix.Joueur1 = ChoisirJoueur(choix.Joueur1, pilote.JoueursEnJeu);
                        GUILayout.Label("Second amoureux :");
                        choix.Joueur2 = ChoisirJoueur(choix.Joueur2, pilote.JoueursEnJeu);
                        BoutonsValiderOuPasser();
                        break;
                    case TypeSaisie.CarteHorsJeu:
                        if (DessinerChoixSurTelephone(e)) break;
                        var cartes = pilote.CartesPourLeVoleur;
                        if (cartes.Count == 0) GUILayout.Label("Aucune carte hors jeu ne peut être prise.");
                        else
                        {
                            int idx = choix.Carte == null ? -1 : cartes.ToList().IndexOf(choix.Carte);
                            int n = Grille(idx, cartes.Select(c => c.Nom).ToArray(), 2);
                            choix.Carte = n >= 0 && n < cartes.Count ? cartes[n] : null;
                        }
                        if (BoutonPrincipal("Valider l'échange") && choix.Carte != null) pilote.ValiderEtape(choix);
                        if (Bouton("Le Voleur garde sa carte")) pilote.PasserEtape();
                        break;
                    case TypeSaisie.Camp:
                        if (Bouton("Simple villageois")) pilote.ValiderEtape(new ChoixEtape());
                        if (Bouton("Loup-Garou")) pilote.ValiderEtape(new ChoixEtape { DevenirLoup = true });
                        break;
                    case TypeSaisie.Infection:
                        if (Bouton($"Infecter {pilote.Nuit.VictimeLoups}")) pilote.ValiderEtape(new ChoixEtape { Infecter = true });
                        if (Bouton("Ne pas infecter")) pilote.PasserEtape();
                        break;
                    case TypeSaisie.Sorciere:
                        DessinerSorciere();
                        break;
                    default:
                        if (BoutonPrincipal(e.Role.Id == IdsCartes.JugeBegue ? "Signe retenu : suivant" : "Suivant")) pilote.PasserEtape();
                        break;
                }
            }

            var suite = pilote.EtapesRestantes.Skip(1).Select(x => x.Role).ToList();
            GUILayout.Space(10);
            GUILayout.Label(suite.Count > 0 ? "Ensuite :" : "C'est le dernier rôle de la nuit.", petit);
            if (suite.Count > 0)
            {
                float cote = Mathf.Min(64, LargeurPage / suite.Count - 6);
                GUILayout.BeginHorizontal();
                foreach (var role in suite) Vignette(role, cote);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
            DessinerEffetsDeLaNuit();
        }

        /// <summary>
        /// Les deux questions du Fossoyeur, toujours affichées toutes les deux. Celle à poser est éclairée ; dessous, en petit,
        /// ce que le MJ garde pour lui.
        /// </summary>
        void DessinerFossoyeur(EtapeReveil e)
        {
            var f = e.Joueurs[0];
            QuestionDuFossoyeur(1, Fossoyeur.QuestionPrendre, !pilote.SecondeQuestion);
            if (!pilote.SecondeQuestion)
            {
                var aide = Fossoyeur.AidePrendre(pilote.Partie, f);
                if (aide != null)
                {
                    GUILayout.Label("Pour toi seul : " + aide, silence);
                    if (BoutonPrincipal("Question suivante")) pilote.PasserEtape();
                }
                else if (!DessinerChoixSurTelephone(e))
                {
                    var perdues = pilote.Partie.PouvoirsADeterrer.ToList();
                    int choisie = Grille(choix.Carte == null ? -1 : perdues.IndexOf(choix.Carte), perdues.Select(c => c.Nom).ToArray(), 2);
                    choix.Carte = choisie >= 0 && choisie < perdues.Count ? perdues[choisie] : null;
                    if (choix.Carte != null)
                    {
                        GUILayout.Label(Fossoyeur.Texte(choix.Carte), petit);
                        if (BoutonPrincipal("Prendre ce pouvoir")) pilote.ValiderEtape(choix);
                    }
                    if (Bouton("Il fait non : question suivante")) pilote.PasserEtape();
                }
            }
            QuestionDuFossoyeur(2, Fossoyeur.QuestionUtiliser, pilote.SecondeQuestion);
            if (!pilote.SecondeQuestion) return;
            GUILayout.Label($"Pour toi seul. Pouvoir récupéré : {f.PouvoirDeterre?.Nom ?? "aucun"}.\n{Fossoyeur.AMimer(pilote.Partie, f)}", silence);
            GUILayout.Label("Rendors-toi.", voix);
            if (pilote.SaisieCourante == TypeSaisie.UnJoueur)
            {
                choix.Joueur1 = ChoisirJoueur(choix.Joueur1, pilote.JoueursEnJeu);
                if (choix.Joueur1 != null && BoutonPrincipal("Valider")) pilote.ValiderEtape(choix);
                if (Bouton("Il ne l'utilise pas : suivant")) pilote.PasserEtape();
            }
            else if (BoutonPrincipal("Suivant")) pilote.PasserEtape();
        }

        void QuestionDuFossoyeur(int numero, string question, bool aPoser)
        {
            GUILayout.Space(6);
            var style = new GUIStyle(aPoser ? voix : petit) { fontSize = aPoser ? 27 : 21 };
            GUILayout.Label($"{numero}. «\u00a0{question.Replace(" ?", "\u00a0?")}\u00a0»", style);
        }

        /// <summary>
        /// Le Voleur ou le Fossoyeur choisit sur son téléphone ; le MJ valide. Renvoie faux tant qu'aucun choix n'est
        /// arrivé : le MJ peut alors le saisir lui-même.
        /// </summary>
        bool DessinerChoixSurTelephone(EtapeReveil e)
        {
            bool deterrer = pilote.SaisieCourante == TypeSaisie.CartePerdue;
            var recu = pilote.ChoixRecu;
            if (recu != null)
            {
                var joueur = pilote.JoueurQuiChoisit;
                GUILayout.Label(recu.Carte != null ? $"{joueur} veut prendre la carte {recu.Carte.Nom}."
                    : deterrer ? $"{joueur} préfère attendre une autre nuit." : $"{joueur} veut garder sa carte Voleur.", titre);
                if (recu.Carte != null) Vignette(recu.Carte, 112);
                if (BoutonPrincipal(deterrer ? recu.Carte != null ? "Valider : il prend ce pouvoir" : "Valider : il attend"
                        : recu.Carte != null ? "Valider l'échange" : "Valider : il n'y a pas d'échange"))
                    pilote.ValiderChoixRecu();
                if (Bouton($"Faire rechoisir le {e.Role.Nom}")) pilote.FaireChoisirSurTelephone();
                return true;
            }
            if (!pilote.PeutChoisirSurTelephone) return false;
            if (pilote.JoueurQuiChoisit != null)
                GUILayout.Label($"{pilote.JoueurQuiChoisit} choisit sur son téléphone…", encadre);
            else if (ATelephone(e))
            {
                GUILayout.Label(deterrer ? "S'il fait oui :" : "Quand tout le village a les yeux fermés :", silence);
                if (BoutonPrincipal("Envoyer les cartes sur son téléphone")) pilote.FaireChoisirSurTelephone();
            }
            GUILayout.Label("Ou saisis son choix toi-même :", petit);
            return false;
        }

        /// <summary>Le joueur réveillé a son téléphone connecté à la salle.</summary>
        bool ATelephone(EtapeReveil e) => salleMJ.Salle.Joueurs.Any(j => j.EstConnecte && e.Joueurs.Any(v => v.Pseudo == j.Pseudo));

        void DessinerCarteAMontrer(float largeur, float hauteur)
        {
            var carte = pilote.CarteAMontrer;
            DessinCarte.Fond(new Rect(0, 0, largeur, hauteur), Theme.Noir);
            float l = Mathf.Min(largeur - 40, (hauteur - 140) * DessinCarte.Proportion);
            var cadre = new Rect((largeur - l) / 2, 30, l, l / DessinCarte.Proportion);
            DessinCarte.Face(cadre, carte.Id, carte.Type == TypeCarte.Race ? "Race" : "Pouvoir", carte.Nom, carte.Texte);

            var styleBas = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            styleBas.normal.textColor = Color.white;
            GUI.Label(new Rect(0, cadre.yMax + 8, largeur, 30), $"Carte de {pilote.JoueurRegarde}", styleBas);
            if (GUI.Button(new Rect(largeur / 2 - 150, cadre.yMax + 44, 300, 62), "Carte montrée : suivant", principal))
                pilote.Continuer();
        }

        void BoutonsValiderOuPasser()
        {
            GUILayout.BeginHorizontal();
            if (BoutonPrincipal("Valider")) pilote.ValiderEtape(choix);
            if (Bouton("Passer sans choix")) pilote.PasserEtape();
            GUILayout.EndHorizontal();
        }

        void DessinerSorciere()
        {
            var p = pilote.Partie;
            // Deux victimes possibles, les nuits où le Loup blanc attaque : elle n'en sauve qu'une.
            if (!p.PotionVieUtilisee)
                foreach (var victime in pilote.Nuit.VictimesASauver)
                {
                    bool avant = choix.Sauver && choix.Victime == victime;
                    bool apres = GUILayout.Toggle(avant, $"Potion de vie : sauver {victime}", GUI.skin.button, Haut);
                    if (apres == avant) continue;
                    choix.Sauver = apres;
                    choix.Victime = apres ? victime : null;
                }

            if (!p.PotionMortUtilisee)
            {
                GUILayout.Label("Potion de mort : empoisonner…");
                choix.Joueur1 = ChoisirJoueur(choix.Joueur1, pilote.JoueursEnJeu);
                if (choix.Joueur1 != null && Bouton("N'empoisonner personne")) choix.Joueur1 = null;
            }
            else choix.Joueur1 = null;

            if (BoutonPrincipal(choix.Sauver || choix.Joueur1 != null ? "Valider" : "La Sorcière ne fait rien"))
                pilote.ValiderEtape(choix);
        }

        void DessinerEffetsDeLaNuit()
        {
            var n = pilote.Nuit;
            if (n == null) return;
            var lignes = new List<(DefinitionCarte Role, string Texte)>();
            if (n.CibleGourgandine != null) lignes.Add((CatalogueCartes.Gourgandine, $"Pouvoir bloqué : {n.CibleGourgandine}"));
            if (n.VictimeLoups != null) lignes.Add((CatalogueCartes.LoupGarou, $"Victime des loups : {n.VictimeLoups}"));
            if (pilote.Partie.LoupBlesse != null) lignes.Add((CatalogueCartes.Chevalier, $"Épée rouillée : {pilote.Partie.LoupBlesse} perdra une carte au réveil"));
            if (n.Infection) lignes.Add((CatalogueCartes.InfectePereDesLoups, $"Infection de {n.VictimeLoups}, au lieu de l'éliminer"));
            if (n.VictimeGrandMechantLoup != null) lignes.Add((CatalogueCartes.GrandMechantLoup, $"Attaque du Grand méchant loup : {n.VictimeGrandMechantLoup}"));
            if (n.VictimeLoupBlanc != null) lignes.Add((CatalogueCartes.LoupBlanc, $"Attaque du Loup blanc : {n.VictimeLoupBlanc}"));
            if (n.Protege != null) lignes.Add((CatalogueCartes.Salvateur, $"Protection : {n.Protege}"));
            if (n.SorciereSauve) lignes.Add((CatalogueCartes.Sorciere, $"Potion de vie : {n.JoueurSauve}"));
            if (n.CibleSorciere != null) lignes.Add((CatalogueCartes.Sorciere, $"Potion de mort : {n.CibleSorciere}"));
            if (n.CibleCorbeau != null) lignes.Add((CatalogueCartes.Corbeau, $"Voix du Corbeau contre {n.CibleCorbeau}"));
            if (lignes.Count == 0) return;
            Section("Cette nuit");
            foreach (var l in lignes) LigneIllustree(l.Role, l.Texte);
        }

        void DessinerAube()
        {
            DebutEncart(Theme.FondNuit, "Cette nuit", "Pour toi seul");
            LignesDeLaNuit();
            FinEncart();

            DebutEncart(Theme.FondMatin, "Avant de réveiller le village", "Vérifie les pertes de la nuit");
            bool cbea = pilote.Partie.Variante == Variante.CBEA;
            GUILayout.Label("Touche les joueurs attaqués qui perdent une carte (en couleur). " +
                            (cbea ? "Touche encore pour deux cartes, puis encore pour aucune. " : "") +
                            "Les amoureux sont sélectionnés ensemble.", petit);
            if (pilote.AubeProposee.Infecte != null)
                GUILayout.Label($"{pilote.AubeProposee.Infecte} est infecté : aucune carte perdue à cause des loups, mais ce joueur devient Loup-Garou.", encadre);
            if (pilote.AubeProposee.AncienResiste != null)
                GUILayout.Label($"{pilote.AubeProposee.AncienResiste} est l'Ancien et résiste à l'attaque des loups : aucune carte perdue à cause d'eux. Garde-le pour toi.", encadre);
            foreach (var j in pilote.JoueursEnJeu)
            {
                int pertes = pertesAube.Perdues(j);
                string texte = pertes == 0 ? j.Pseudo
                    : pertes == 1 ? $"{j} perd {j.ProchaineCarteAPerdre.Definition.Nom}"
                    : $"{j} perd ses deux cartes";
                if (pertesAube.ParAmour(j)) texte += $"\n(en couple avec {pilote.Partie.AmoureuxDe(j)})";
                GUILayout.BeginHorizontal();
                Vignette(j.ProchaineCarteAPerdre.Definition, 60);
                if (GUILayout.Toggle(pertes > 0, texte, GUI.skin.button, GUILayout.MinHeight(60)) != pertes > 0) pertesAube.Toucher(j);
                GUILayout.EndHorizontal();
            }
            FinEncart();
            if (BoutonPrincipal("Confirmer : le village se réveille"))
            {
                pilote.ConfirmerAube(pertesAube.Attaques);
                selectionJour = null;
            }
        }

        // ==================================================================
        // Jour

        void DessinerJour()
        {
            var p = pilote.Partie;
            DessinerNuitEtMatin();
            DebutEncart(Theme.FondJour, "Pendant la journée", null);
            DessinerAnnoncesDeLaJournee();
            DessinerAnnonceDuVote();

            switch (pilote.EtapeDuJour)
            {
                case EtapeJour.Decision: DessinerDecision(); break;
                case EtapeJour.ElectionMaire: DessinerElection(); break;
                case EtapeJour.Vote: DessinerVote(); break;
                default:
                    Section("Fin de la journée");
                    if (BoutonPrincipal($"Le village s'endort : commencer la nuit {p.NumeroNuit + 1}"))
                        pilote.PasserALaNuit();
                    break;
            }

            if (pilote.JugeBeguePeutAgir && pilote.EtapeDuJour != EtapeJour.Decision && pilote.EtapeDuJour != EtapeJour.ElectionMaire)
            {
                GUILayout.Space(8);
                if (Bouton($"Le Juge bègue ({p.JoueurAvecCarte(IdsCartes.JugeBegue)}) a fait son signe : second vote aujourd'hui"))
                    pilote.JugeBegueDemandeUnSecondVote();
            }
            FinEncart();
        }

        /// <summary>
        /// Deux encarts de couleurs différentes : ce qui s'est passé la nuit, pour le MJ seul, puis ce qu'il
        /// révèle au village. Ils se replient quand la journée avance, et se rouvrent d'un toucher.
        /// </summary>
        void DessinerNuitEtMatin()
        {
            var matin = pilote.AnnoncesDuJour.FirstOrDefault();
            if (matin == null) return;
            // Seulement au début d'une image : Unity redessine la page plusieurs fois et doit y trouver les mêmes éléments.
            if (Event.current.type == EventType.Layout)
            {
                var maintenant = (pilote.EtapeDuJour, pilote.AnnoncesDuJour.Count);
                if (matinAffiche != matin) nuitOuverte = matinOuvert = true;
                else if (maintenant != avancee) nuitOuverte = matinOuvert = false;
                matinAffiche = matin;
                avancee = maintenant;
            }

            if (EncartRepliable(Theme.FondNuit, "Cette nuit", "Pour toi seul", ref nuitOuverte))
            {
                LignesDeLaNuit();
                foreach (var l in matin.PourLeMJ) GUILayout.Label(l, encadre);
            }
            FinEncart();
            if (EncartRepliable(Theme.FondMatin, "À révéler ce matin", "À dire au village", ref matinOuvert))
                foreach (var l in matin.Lignes) GUILayout.Label(l, encadre);
            FinEncart();
        }

        /// <summary>Ce que chaque rôle a fait la nuit dernière, dans l'ordre de réveil.</summary>
        void LignesDeLaNuit()
        {
            var faits = pilote.FaitsDeLaNuit;
            if (faits.Count == 0) GUILayout.Label("Aucun rôle n'a agi.", petit);
            foreach (var f in faits) LigneIllustree(f.Role, f.Texte);
        }

        /// <summary>Les votes et les tirs du Chasseur de la journée : à dire au village, puis la cause pour le MJ.</summary>
        void DessinerAnnoncesDeLaJournee()
        {
            foreach (var annonce in pilote.AnnoncesDuJour.Skip(1))
            {
                Section("À annoncer : " + annonce.Titre);
                foreach (var l in annonce.Lignes) GUILayout.Label(l, encadre);
                foreach (var l in annonce.PourLeMJ) GUILayout.Label("Pour toi seul : " + l, petit);
            }
        }

        // ------------------------------------------------------------------
        // Encarts de couleur

        void DebutEncart(Color fond, string nom, string precision)
        {
            OuvrirEncart(fond);
            GUILayout.Label(nom, titre);
            if (precision != null) GUILayout.Label(precision, petit);
        }

        void OuvrirEncart(Color fond)
        {
            const int marge = 10;
            GUILayout.Space(8);
            retrait = 2 * marge;
            var style = new GUIStyle { padding = new RectOffset(marge, marge, 8, 10) };
            style.normal.background = Theme.Uni(fond);
            GUILayout.BeginVertical(style);
        }

        /// <summary>Un encart dont on touche le titre pour l'ouvrir ou le replier. Renvoie vrai s'il est ouvert.</summary>
        bool EncartRepliable(Color fond, string nom, string precision, ref bool ouvert)
        {
            const float bouton = 92;
            OuvrirEncart(fond);
            var ligne = GUILayoutUtility.GetRect(10, 56, GUILayout.ExpandWidth(true));
            var gauche = new GUIStyle(titre) { alignment = TextAnchor.MiddleLeft, wordWrap = false, fontSize = 29 };
            GUI.Label(new Rect(ligne.x, ligne.y - 4, ligne.width - bouton, 38), nom, gauche);
            GUI.Label(new Rect(ligne.x, ligne.y + 26, ligne.width - bouton, 30), precision, petit);
            // Tout le titre réagit au doigt, pas seulement le mot.
            bool avant = ouvert;
            DessinCarte.Texte(new Rect(ligne.xMax - bouton, ligne.y, bouton, 48), avant ? "Replier" : "Ouvrir", 20, Theme.Ocre, true);
            if (GUI.Button(ligne, GUIContent.none, GUIStyle.none)) ouvert = !ouvert;
            return avant;
        }

        void FinEncart()
        {
            GUILayout.EndVertical();
            retrait = 0;
        }

        void LigneIllustree(DefinitionCarte role, string texte)
        {
            GUILayout.BeginHorizontal();
            Vignette(role, 48);
            GUILayout.Label(texte, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft }, GUILayout.MinHeight(48));
            GUILayout.EndHorizontal();
        }

        // ------------------------------------------------------------------
        // Annuler

        /// <summary>
        /// Toujours en bas du déroulé, avec le nom de ce qui sera annulé. Deux touches, pour qu'un doigt posé
        /// par erreur ne défasse rien.
        /// </summary>
        void DessinerAnnuler()
        {
            if (pilote?.DerniereAction == null) return;
            GUILayout.Space(18);
            bool confirmer = Time.realtimeSinceStartup < finConfirmationAnnuler;
            if (!Bouton(confirmer ? "Touche encore pour annuler" : $"Annuler la dernière action\n({pilote.DerniereAction})")) return;
            finConfirmationAnnuler = confirmer ? 0 : Time.realtimeSinceStartup + 3;
            if (!confirmer) return;
            pilote.Annuler();
            // Aucune sélection faite après l'action annulée ne doit rester à l'écran.
            idEtapeDuChoix = null;
            selectionJour = votantSaisi = null;
            urneAffichee = 0;
            if (pilote.AubeProposee != null) pertesAube = new PertesDuReveil(pilote.Partie, pilote.AubeProposee.PerdentUneCarte);
        }

        /// <summary>Quand les débats sont finis, le MJ affiche « Vote en cours » sur les téléphones.</summary>
        void DessinerAnnonceDuVote()
        {
            // Dans l'application, c'est l'ouverture du vote qui l'annonce.
            if (pilote.Partie.Options.ModeVote == ModeVote.DansApplication) return;
            if (!salleMJ.Ouverte || (pilote.EtapeDuJour != EtapeJour.Vote && pilote.EtapeDuJour != EtapeJour.ElectionMaire)) return;
            GUILayout.Space(8);
            if (Bouton(pilote.VoteAnnonce
                    ? "Retirer « Vote en cours » des téléphones"
                    : "Débats terminés : afficher « Vote en cours » sur les téléphones"))
                pilote.VoteAnnonce = !pilote.VoteAnnonce;
        }

        void DessinerDecision()
        {
            var d = pilote.DecisionCourante;
            var p = pilote.Partie;
            IEnumerable<Joueur> candidats;
            if (d.Type == TypeDecision.ChasseurDoitTirer)
            {
                Section("Le Chasseur tire");
                GUILayout.Label($"{d.Joueur} a perdu sa carte Chasseur. Une fois les annonces ci-dessus faites, il désigne un joueur, qui perd une carte.");
                candidats = p.JoueursEnJeu.Where(j => j != d.Joueur);
            }
            else
            {
                Section("Le Capitaine transmet sa carte");
                GUILayout.Label($"{d.Joueur} ne peut plus être Capitaine : il donne la carte de Capitaine au joueur de son choix.");
                candidats = p.JoueursEnJeu.Where(j => j != d.Joueur && j.PeutEtreMaire);
            }
            selectionJour = ChoisirJoueur(selectionJour, candidats.ToList());
            if (BoutonPrincipal("Valider") && pilote.SaisirDecision(selectionJour))
                selectionJour = null;
        }

        void DessinerElection()
        {
            var p = pilote.Partie;
            Section("Élection du Capitaine");
            VignetteMaire(112);
            GUILayout.Label("Le Capitaine sert uniquement à départager une égalité au vote.", petit);

            if (p.Options.ModeVote == ModeVote.Physique)
            {
                GUILayout.Label("Le village vote à main levée. Saisis l'élu :");
                selectionJour = ChoisirJoueur(selectionJour, p.JoueursEnJeu.Where(j => j.PeutEtreMaire).ToList());
                if (BoutonPrincipal("Valider l'élu") && pilote.ElireMaire(selectionJour))
                    selectionJour = null;
                return;
            }

            if (pilote.Election != null && pilote.Election.Tour == 2)
                GUILayout.Label("Revote entre les ex aequo : " + string.Join(", ", pilote.Election.Candidats) +
                                ". Si l'égalité persiste, le Capitaine est tiré au sort.", encadre);
            if (!DessinerUrne()) return;

            var tete = pilote.Election.EnTete();
            if (tete.Count > 1)
                GUILayout.Label("Égalité entre " + string.Join(", ", tete) +
                                (pilote.Election.Tour == 1 ? " : on revotera entre eux." : " : le Capitaine sera tiré au sort."));
            if (BoutonPrincipal("Valider l'élection")) pilote.ValiderElection();
        }

        void DessinerVote()
        {
            var p = pilote.Partie;
            Section(pilote.VotesRestantsAujourdhui > 1 ? "Vote du village (deux votes aujourd'hui)" : "Vote du village");
            if (p.Maire != null) GUILayout.Label($"Capitaine : {p.Maire}", petit);
            var nePeuventPasVoter = p.JoueursEnJeu.Where(j => !j.PeutVoter).ToList();
            if (nePeuventPasVoter.Count > 0) GUILayout.Label("Ne votent plus : " + string.Join(", ", nePeuventPasVoter), petit);

            if (p.Options.ModeVote == ModeVote.Physique)
            {
                GUILayout.Label("Les joueurs pointent du doigt. Saisis le joueur désigné :");
                GUILayout.Label("En cas d'égalité, saisis le joueur choisi par le Capitaine parmi les ex aequo.", petit);
                selectionJour = ChoisirJoueur(selectionJour, pilote.JoueursEnJeu);
                if (BoutonPrincipal("Valider") && pilote.EliminerParVote(selectionJour)) selectionJour = null;
                return;
            }

            if (p.MarqueCorbeau != null && p.MarqueCorbeau.EstEnJeu)
                GUILayout.Label($"Les 2 voix du Corbeau contre {p.MarqueCorbeau} s'ajoutent toutes seules.", petit);
            if (!DessinerUrne()) return;

            var tete = pilote.VoteEnCours.EnTete();
            Joueur choixDuMaire = null;
            if (tete.Count > 1)
            {
                GUILayout.Label($"Égalité : le Capitaine ({p.Maire}) choisit parmi les ex aequo :");
                selectionJour = ChoisirJoueur(selectionJour, tete);
                choixDuMaire = selectionJour;
            }
            else if (tete.Count == 1) GUILayout.Label($"Le village désigne {tete[0]}.");

            if (BoutonPrincipal("Valider le résultat") && pilote.ValiderVote(choixDuMaire))
                selectionJour = null;
        }

        /// <summary>
        /// Vote dans l'application : le MJ ouvre le vote, suit qui a voté, puis le clôt.
        /// Renvoie vrai quand le vote est clos et que le résultat est à valider.
        /// </summary>
        bool DessinerUrne()
        {
            if (urneAffichee != pilote.NumeroScrutin)
            {
                urneAffichee = pilote.NumeroScrutin;
                votantSaisi = selectionJour = null;
                detailVisible = revoteOuvert = false;
            }
            var urne = pilote.Urne;
            bool aOuvrir = urne == null || (!pilote.UrneOuverte && !revoteOuvert && pilote.Election?.Tour == 2);
            if (aOuvrir)
            {
                if (BoutonPrincipal("Débats terminés : ouvrir le vote") && pilote.OuvrirUrne())
                {
                    // Ouvrir un premier vote change son numéro ; un revote garde le sien.
                    urneAffichee = pilote.NumeroScrutin;
                    votantSaisi = selectionJour = null;
                    detailVisible = false;
                    revoteOuvert = true;
                }
                return false;
            }

            int total = urne.Votants.Count;
            var attendus = urne.EnAttente;
            GUILayout.Label($"Bulletins : {total - attendus.Count} sur {total}", titre);
            if (attendus.Count > 0) GUILayout.Label("On attend : " + string.Join(", ", attendus), encadre);

            if (pilote.UrneOuverte)
            {
                DessinerSaisieDUnBulletin(urne);
                GUILayout.Space(8);
                if (BoutonPrincipal(attendus.Count > 0 ? "Clore le vote sans attendre les autres" : "Tout le monde a voté : clore le vote"))
                {
                    pilote.CloreUrne();
                    votantSaisi = null;
                }
                return false;
            }

            var voix = urne.CompterLesVoix();
            GUILayout.Label((pilote.Partie.Options.VoixVisibles ? "Résultat, montré aux joueurs quand tu le valides : " : "Résultat, visible par toi seul : ") + (voix.Count == 0 ? "aucune voix"
                : string.Join(", ", voix.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key.Place).Select(kv => $"{kv.Key} {kv.Value}"))), encadre);
            if (urne.Abstentions.Count > 0) GUILayout.Label($"Abstentions : {urne.Abstentions.Count}", petit);
            if (detailVisible)
                foreach (var j in urne.Votants.Where(urne.AVote))
                    GUILayout.Label($"{j} : {(urne.Bulletins.TryGetValue(j, out var cible) ? cible.ToString() : "s'abstient")}", petit);
            GUILayout.BeginHorizontal();
            if (Bouton(detailVisible ? "Cacher qui a voté quoi" : "Voir qui a voté quoi")) detailVisible = !detailVisible;
            if (Bouton("Rouvrir le vote")) pilote.OuvrirUrne();
            GUILayout.EndHorizontal();
            return true;
        }

        /// <summary>Pour un joueur sans téléphone, ou dont le téléphone est déconnecté.</summary>
        void DessinerSaisieDUnBulletin(Urne urne)
        {
            Section("Saisir un bulletin à la place d'un joueur");
            if (votantSaisi != null && !urne.Votants.Contains(votantSaisi)) votantSaisi = null;
            if (votantSaisi == null)
            {
                GUILayout.Label("Pour un joueur sans téléphone. Les autres votent eux-mêmes.", petit);
                votantSaisi = ChoisirJoueur(null, urne.Votants);
                return;
            }

            GUILayout.Label($"Choix de {votantSaisi} :");
            var cible = ChoisirJoueur(null, urne.CandidatsPour(votantSaisi));
            bool termine = cible != null && pilote.SaisirBulletin(votantSaisi, cible);
            GUILayout.BeginHorizontal();
            if (urne.AbstentionPermise && Bouton("S'abstient")) termine = pilote.SaisirBulletin(votantSaisi, null);
            if (urne.AVote(votantSaisi) && Bouton("Annuler son bulletin"))
            {
                pilote.RetirerBulletin(votantSaisi);
                termine = true;
            }
            if (Bouton("Retour")) termine = true;
            GUILayout.EndHorizontal();
            if (termine) votantSaisi = null;
        }

        void DessinerFin()
        {
            Section("Fin de la partie");
            GUILayout.Label(PiloteMJ.TexteVictoire(pilote.Vainqueur), titre);
            if (salleMJ.Ouverte)
            {
                if (pilote.FinRevelee) GUILayout.Label("Les joueurs voient le vainqueur et toutes les cartes sur leur téléphone.", encadre);
                else
                {
                    GUILayout.Label("Vérifie d'abord que la partie est bien finie : ensuite, les joueurs verront toutes les cartes.", petit);
                    if (BoutonPrincipal("Montrer la fin aux joueurs")) pilote.RevelerLaFin();
                }
            }
            Section("Toutes les cartes");
            foreach (var j in pilote.Partie.Joueurs)
            {
                GUILayout.BeginHorizontal(peau.box);
                foreach (var c in j.Cartes.OrderBy(c => c.Definition.Type)) Vignette(c.Definition, 60);
                GUILayout.Label($"{j.Pseudo}{(j.EstEnJeu ? "" : " (éliminé)")}\n{string.Join(", ", j.Cartes.OrderBy(c => c.Definition.Type).Select(c => c.Definition.Nom))}" +
                                (j.ChoisitLoup == null ? "" : j.ChoisitLoup == true ? ", a choisi les loups" : ", a choisi le village") +
                                (pilote.Partie.VictimeInfectee == j ? ", infecté" : j.EstDevenuLoup ? ", devenu loup" : ""));
                GUILayout.EndHorizontal();
            }
            if (Bouton("Continuer quand même (pour corriger une erreur)")) pilote.ContinuerMalgreLaVictoire();
            BoutonNouvellePartie();
        }

        // ==================================================================
        // Onglet Joueurs : tout ce que le MJ doit voir

        void DessinerJoueurs()
        {
            if (confirmerNouvellePartie) BoutonNouvellePartie();
            if (pilote == null) return; // le MJ vient d'abandonner la partie
            // La salle n'occupe la page que si elle a besoin du MJ.
            bool probleme = salleMJ.Erreur != null || salleMJ.EnCours || salleMJ.RelaisInjoignable
                            || (salleMJ.Ouverte && salleMJ.Salle.Joueurs.Any(j => !j.EstConnecte));
            if (!probleme && Bouton(salleDepliee ? "Replier la salle" : salleMJ.Ouverte ? $"Salle {salleMJ.Code} : tous connectés" : "Salle en ligne : fermée"))
                salleDepliee = !salleDepliee;
            if (probleme || salleDepliee) DessinerSalle();

            var p = pilote.Partie;
            foreach (var j in p.Joueurs)
            {
                GUILayout.Space(6);
                GUILayout.BeginVertical(GUI.skin.box);
                var marques = new List<string>();
                if (p.Maire == j) marques.Add("Capitaine");
                var aime = p.AmoureuxDe(j);
                if (aime != null) marques.Add($"amoureux de {aime}");
                if (p.EnfantSauvage == j) marques.Add($"mentor : {p.Mentor}");
                if (p.Mentor == j) marques.Add($"mentor de {p.EnfantSauvage}");
                if (j.ChoisitLoup != null) marques.Add(j.ChoisitLoup == true ? "a choisi les loups" : "a choisi le village");
                if (p.LoupBlesse == j) marques.Add("blessé par le Chevalier");
                if (p.VictimeInfectee == j) marques.Add("infecté, devenu loup");
                else if (j.EstDevenuLoup) marques.Add("devenu loup");
                if (j.PouvoirDeterre != null) marques.Add($"a déterré {j.PouvoirDeterre.Nom}");
                if (!j.PeutVoter) marques.Add("ne vote plus");

                GUILayout.BeginHorizontal();
                GUILayout.Label($"{j.Place + 1}. {j.Pseudo}", titre);
                if (p.Maire == j) VignetteMaire(48);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                foreach (var c in j.Cartes.OrderBy(c => c.Definition.Type)) Vignette(c.Definition, 88, c.Perdue);
                GUILayout.BeginVertical();
                GUILayout.Label(!j.EstEnJeu ? "Éliminé" : j.CartesRestantes > 1 ? $"{j.CartesRestantes} vies" : "1 vie");
                GUILayout.Label($"Camp : {NomCamp(p.CampActuel(j))}", new GUIStyle(petit) { normal = { textColor = CouleurCamp(p.CampActuel(j)) } });
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
                GUILayout.Label(NomsDesCartes(j));
                if (marques.Count > 0) GUILayout.Label(string.Join(", ", marques), new GUIStyle(petit) { normal = { textColor = Theme.Ocre } });

                if (joueurCorrige != j)
                {
                    if (GUILayout.Button("Corriger…", GUILayout.Width(120))) joueurCorrige = j;
                }
                else
                {
                    GUI.enabled = j.EstEnJeu;
                    if (Bouton("Retirer une carte")) pilote.RetirerCarte(j);
                    GUI.enabled = j.Cartes.Any(c => c.Perdue);
                    if (Bouton("Rendre une carte")) pilote.RendreCarte(j);
                    GUI.enabled = true;
                    if (Bouton("Fin de la correction")) joueurCorrige = null;
                }
                GUILayout.EndVertical();
            }

            Section("Pouvoirs et effets");
            GUILayout.Label($"Potion de vie : {(p.PotionVieUtilisee ? "utilisée" : "disponible")}\n" +
                            $"Potion de mort : {(p.PotionMortUtilisee ? "utilisée" : "disponible")}");
            GUILayout.Label($"Juge bègue : {(p.JugeBegueAUtiliseSonPouvoir ? "pouvoir utilisé" : "pouvoir disponible")}");
            if (p.Joueurs.Any(j => j.Cartes.Any(c => c.Definition.Id == IdsCartes.InfectePereDesLoups)))
                GUILayout.Label($"Infection : {(p.InfectionUtilisee ? "utilisée" : "disponible")}");
            bool Joue(string id) => p.Joueurs.Any(j => j.Cartes.Any(c => c.Definition.Id == id));
            if (p.PouvoirsEteints)
            {
                var gardent = p.JoueursEnJeu.Where(j => !j.SansPouvoir && j.Pouvoir?.Perdue == false).Select(j => j.Pseudo).ToList();
                GUILayout.Label("L'Ancien a été tué par le village : les villageois ont perdu leurs pouvoirs. " +
                                (gardent.Count > 0 ? "Gardent le leur : " + string.Join(", ", gardent) + "." : "Aucun loup n'a encore de Pouvoir."));
            }
            if (Joue(IdsCartes.Ancien)) GUILayout.Label($"Résistance de l'Ancien : {(p.AncienAResiste ? "utilisée" : "disponible")}");
            if (Joue(IdsCartes.GrandMechantLoup)) GUILayout.Label($"Second réveil du Grand méchant loup : {(p.SecondReveilPerdu ? "perdu" : "possible")}");
            if (Joue(IdsCartes.Renard)) GUILayout.Label($"Flair du Renard : {(p.FlairPerdu ? "perdu" : "intact")}");
            if (p.DernierProtege != null) GUILayout.Label($"Dernier protégé du Salvateur : {p.DernierProtege}");
            if (p.DerniereCibleGourgandine != null) GUILayout.Label($"Dernière cible de la Gourgandine : {p.DerniereCibleGourgandine}");
            if (p.MarqueCorbeau != null) GUILayout.Label($"Marque du Corbeau pour ce vote : {p.MarqueCorbeau}");
            DessinerCartesNonDistribuees();
            DessinerEffetsDeLaNuit();
            GUILayout.Space(8);
            if (!confirmerNouvellePartie) BoutonNouvellePartie();
        }

        /// <summary>« Ange (perdue), Voyante » : la Race, puis le Pouvoir.</summary>
        static string NomsDesCartes(Joueur j) => string.Join(", ", j.Cartes.OrderBy(c => c.Definition.Type)
            .Select(c => c.Definition.Nom + (c.Perdue ? " (perdue)" : "")));

        static Color CouleurCamp(Camp c) =>
            c == Camp.Loups ? new Color(1f, 0.5f, 0.35f) : c == Camp.Village ? new Color(0.5f, 0.8f, 0.72f) : Theme.Ocre;

        static string NomCamp(Camp c)
        {
            switch (c)
            {
                case Camp.Village: return "village";
                case Camp.Loups: return "loups";
                case Camp.Solitaire: return "solitaire";
                default: return "variable";
            }
        }

        void DessinerCartesNonDistribuees()
        {
            var p = pilote.Partie;
            if (p.CartesHorsJeu.Count > 0) GUILayout.Label("Cartes du Voleur, non distribuées : " + string.Join(", ", p.CartesHorsJeu.Select(c => c.Nom)), petit);
            if (p.CartesEcartees.Count > 0) GUILayout.Label("Cartes écartées au hasard : " + string.Join(", ", p.CartesEcartees.Select(c => c.Nom)), petit);
        }

        /// <summary>
        /// Un encart par nuit et par jour, le plus récent en haut ; dedans, tout se lit dans l'ordre. Un mort
        /// ressort en rouge et en gras, avec son nom et ses rôles.
        /// </summary>
        void DessinerJournal()
        {
            var moments = new List<(string Nom, List<EntreeJournal> Lignes)>();
            foreach (var e in pilote.Partie.Journal)
            {
                if (moments.Count == 0 || moments[moments.Count - 1].Nom != e.Moment) moments.Add((e.Moment, new List<EntreeJournal>()));
                moments[moments.Count - 1].Lignes.Add(e);
            }
            if (moments.Count == 0) GUILayout.Label("Rien pour l'instant.", petit);
            var mort = new GUIStyle(petit) { font = Theme.PoliceGrasse, fontSize = 23 };
            Theme.Couleur(mort, Theme.RougeVif);
            for (int i = moments.Count - 1; i >= 0; i--)
            {
                DebutEncart(moments[i].Nom.StartsWith("Nuit") ? Theme.FondNuit : Theme.FondMatin, moments[i].Nom, null);
                foreach (var e in moments[i].Lignes) GUILayout.Label(e.Texte, e.EstUneMort ? mort : petit);
                FinEncart();
            }
        }

        // ==================================================================
        // Petits outils

        void Section(string texte)
        {
            GUILayout.Space(10);
            GUILayout.Label(texte, titre);
        }

        static void VignetteMaire(float cote) =>
            DessinCarte.Image(GUILayoutUtility.GetRect(cote, cote, GUILayout.Width(cote), GUILayout.Height(cote)), "maire");

        /// <summary>
        /// Grille de boutons assez hauts pour leur texte. Unity attend la hauteur de la grille entière,
        /// pas celle d'une ligne : trop petite, elle écrase les boutons et les noms disparaissent.
        /// </summary>
        int Grille(int index, string[] textes, int colonnes)
        {
            const float ecart = 8;
            float largeurBouton = LargeurPage / colonnes - ecart;
            float ligne = Mathf.Max(56, textes.Max(t => GUI.skin.button.CalcHeight(new GUIContent(t), largeurBouton)));
            int lignes = (textes.Length + colonnes - 1) / colonnes;
            return GUILayout.SelectionGrid(index, textes, colonnes, GUILayout.Height(lignes * (ligne + ecart)));
        }

        /// <summary>Grille de boutons, un par joueur ; renvoie le joueur sélectionné.</summary>
        Joueur ChoisirJoueur(Joueur actuel, IReadOnlyList<Joueur> candidats)
        {
            if (candidats.Count == 0) { GUILayout.Label("Aucun joueur possible."); return null; }
            int index = actuel == null ? -1 : candidats.ToList().IndexOf(actuel);
            int choisi = Grille(index, candidats.Select(j => j.Pseudo).ToArray(), 2);
            return choisi >= 0 && choisi < candidats.Count ? candidats[choisi] : null;
        }

        void BoutonNouvellePartie()
        {
            if (!confirmerNouvellePartie)
            {
                if (Bouton("Nouvelle partie…")) confirmerNouvellePartie = true;
                return;
            }
            GUILayout.Label("Abandonner cette partie et revenir à la préparation ?");
            GUILayout.BeginHorizontal();
            if (Bouton("Oui, nouvelle partie"))
            {
                pilote = null;
                // Aucune saisie de l'ancienne partie ne doit passer dans la nouvelle.
                joueurCorrige = selectionJour = votantSaisi = null;
                idEtapeDuChoix = null;
                pertesAube = null;
                urneAffichee = 0;
                matinAffiche = null;
                salleDepliee = false;
                ongletPreparation = 0;
                salleMJ.Salle.RevenirALaPreparation();
                confirmerNouvellePartie = false;
                defilement = Vector2.zero;
            }
            if (Bouton("Non")) confirmerNouvellePartie = false;
            GUILayout.EndHorizontal();
        }
    }
}
