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
        GUIStyle titre, texte, bouton, champ, erreur;

        void Awake()
        {
            // L'écran du MJ attend que l'on ait choisi ce rôle.
            ecranMJ = GetComponent<EcranMJ>();
            if (ecranMJ != null) ecranMJ.enabled = false;
        }

        void Start()
        {
            if (Screen.dpi > 0) zoom = Mathf.Clamp(Screen.dpi / 150f, 1f, 3.5f);
            pseudo = PlayerPrefs.GetString(ClePseudo, "");
        }

        /// <summary>Le téléphone est verrouillé ou l'on change d'application : les cartes se recachent.</summary>
        void OnApplicationPause(bool enPause)
        {
            if (enPause) affichage.ToutCacher();
        }

        void Update() => affichage.Actualiser(entree != null ? entree.MaPartie : null);

        void OnGUI()
        {
            PreparerStyles();
            GUI.matrix = Matrix4x4.Scale(new Vector3(zoom, zoom, 1f));
            if (affichage.EnPartie)
            {
                if (affichage.Dessiner(Screen.width / zoom, Screen.height / zoom)) entree.Quitter();
                return;
            }

            GUILayout.BeginArea(new Rect(16, 16, Screen.width / zoom - 32, Screen.height / zoom - 32));
            defilement = GUILayout.BeginScrollView(defilement);

            if (entree == null) DessinerChoix();
            else if (entree.Etat != null) DessinerSalle(entree.Etat);
            else if (entree.EnCours) DessinerAttente();
            else DessinerEntree();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void PreparerStyles()
        {
            if (titre != null) return;
            titre = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, wordWrap = true };
            texte = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
            bouton = new GUIStyle(GUI.skin.button) { fontSize = 20, fixedHeight = 56, wordWrap = true };
            champ = new GUIStyle(GUI.skin.textField) { fontSize = 24, fixedHeight = 44 };
            erreur = new GUIStyle(GUI.skin.box) { fontSize = 16, wordWrap = true, alignment = TextAnchor.MiddleLeft };
            erreur.normal.textColor = new Color(1f, 0.45f, 0.45f);
        }

        void DessinerChoix()
        {
            GUILayout.Label("Loup-Garou", titre);
            GUILayout.Space(20);
            if (GUILayout.Button("Je suis un joueur", bouton)) entree = gameObject.AddComponent<EntreeJoueur>();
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
            if (entree.PeutRevenir && GUILayout.Button("Revenir dans la partie", bouton)) entree.Revenir();

            GUILayout.Space(12);
            GUILayout.Label("Code donné par le MJ", texte);
            code = GUILayout.TextField(code, 12, champ).ToUpperInvariant();
            GUILayout.Label("Ton pseudo", texte);
            pseudo = GUILayout.TextField(pseudo, SalleAttente.LongueurPseudoMax, champ);
            GUILayout.Space(12);
            if (GUILayout.Button("Rejoindre", bouton))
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
