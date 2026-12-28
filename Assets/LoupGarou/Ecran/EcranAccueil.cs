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
            affichage.EnvoyerVol = v => { if (entree != null) entree.Voler(v); };
            zoom = PageWeb.Zoom();
            pseudo = PlayerPrefs.GetString(ClePseudo, "");
        }

        /// <summary>Le téléphone est verrouillé ou l'on change d'application : les cartes se recachent.</summary>
        void OnApplicationPause(bool enPause)
        {
            if (enPause) affichage.ToutCacher();
        }

        void Update()
        {
            PageWeb.Actualiser();
            PageWeb.GarderAllume(entree != null && entree.Etat != null);
            if (PageWeb.VientDEtreCachee()) affichage.ToutCacher();
            affichage.Actualiser(entree != null ? entree.MaPartie : null, Time.unscaledDeltaTime);
        }

        void OnGUI()
        {
            Theme.Appliquer();
            PreparerStyles();
            GUI.matrix = Matrix4x4.Scale(new Vector3(zoom, zoom, 1f));
            float largeur = Screen.width / zoom, hauteur = Screen.height / zoom;
            if (affichage.EnPartie)
            {
                if (affichage.Dessiner(largeur, hauteur)) entree.Quitter();
                return;
            }

            Theme.Decor(new Rect(0, 0, largeur, hauteur), "fond-accueil", Theme.Rouge);
            float haut = DessinerEnseigne(largeur, hauteur);

            // Le contenu est posé sur une feuille, comme les pages du recueil.
            float l = Mathf.Min(largeur - 32, 480);
            float h = entree == null ? Mathf.Min(176, hauteur - haut - 16) : hauteur - haut - 16;
            var feuille = new Rect((largeur - l) / 2, haut, l, h);
            DessinCarte.Fond(feuille, Theme.Noir);
            DessinCarte.Fond(new Rect(feuille.x + 3, feuille.y + 3, l - 6, h - 6), Theme.Creme);
            GUILayout.BeginArea(new Rect(feuille.x + 16, feuille.y + 16, l - 32, h - 32));
            defilement = GUILayout.BeginScrollView(defilement);
            PageWeb.DebutZone(largeur, hauteur, new Vector2(feuille.x + 16, feuille.y + 16), defilement);

            if (entree == null) DessinerChoix();
            else if (entree.Etat != null) DessinerSalle(entree.Etat);
            else if (entree.EnCours) DessinerAttente();
            else DessinerEntree();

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

        /// <summary>
        /// Le titre en haut de l'écran, ou l'image Resources/LoupGarou/logo si elle existe.
        /// Renvoie la hauteur où commence le contenu.
        /// </summary>
        float DessinerEnseigne(float largeur, float hauteur)
        {
            bool accueil = entree == null;
            var logo = accueil ? Theme.Image("logo") : null;
            if (logo != null)
            {
                float cote = Mathf.Min(largeur - 32, hauteur - 176 - 48);
                if (cote > 80)
                {
                    float y = Mathf.Max(16, (hauteur - 176 - 32 - cote) / 2);
                    GUI.DrawTexture(new Rect((largeur - cote) / 2, y, cote, cote), logo, ScaleMode.ScaleToFit);
                    return y + cote + 16;
                }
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
            if (GUILayout.Button("Je suis un joueur", principal)) entree = gameObject.AddComponent<EntreeJoueur>();
            GUILayout.Space(12);
            if (GUILayout.Button("Je suis le MJ", bouton))
            {
                if (ecranMJ == null) ecranMJ = gameObject.AddComponent<EcranMJ>();
                ecranMJ.enabled = true;
                enabled = false;
            }
        }

        void DessinerEntree()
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
        }

        void DessinerAttente()
        {
            GUILayout.Label(entree.RetourEnCours ? "Connexion perdue, je te reconnecte…" : "Connexion en cours…", titre);
            GUILayout.Label(entree.Etape, texte);
            if (entree.RetourEnCours) GUILayout.Label("Ta place est gardée.", texte);
            GUILayout.Space(20);
            if (GUILayout.Button("Annuler", bouton)) entree.Annuler();
        }

        void DessinerSalle(EtatSalle etat)
        {
            GUILayout.Label($"Bienvenue {etat.TonPseudo}", titre);
            GUILayout.Label(etat.PartieLancee
                ? "La partie commence. Tes cartes arrivent…"
                : "Tu es dans la salle. Le MJ va bientôt lancer la partie.", texte);
            GUILayout.Space(12);
            GUILayout.Label($"Joueurs ({etat.Pseudos.Count})", titre);
            foreach (var p in etat.Pseudos) GUILayout.Label("• " + p, texte);
            GUILayout.Space(20);
            if (GUILayout.Button("Quitter la salle", bouton)) entree.Quitter();
        }
    }
}
