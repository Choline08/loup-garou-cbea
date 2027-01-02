using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;

namespace LoupGarou.Ecran
{
    /// <summary>
    /// Version Web (Safari sur iPhone) : clavier, taille de l'interface, écran qui reste allumé et page
    /// mise de côté. Partout ailleurs, ces méthodes gardent le comportement normal de Unity.
    /// </summary>
    static class PageWeb
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool Active => true;

        [DllImport("__Internal")] static extern void LG_Demarrer();
        [DllImport("__Internal")] static extern float LG_Densite();
        [DllImport("__Internal")] static extern int LG_Tactile();
        [DllImport("__Internal")] static extern int LG_Masquages();
        [DllImport("__Internal")] static extern void LG_GarderAllume(int oui);
        [DllImport("__Internal")] static extern int LG_ChampPlacer(string nom, string valeur, int max, int majuscules,
            float x, float y, float l, float h);
        [DllImport("__Internal")] static extern int LG_CopierPlacer(string nom, string texte, float x, float y, float l, float h);
        [DllImport("__Internal")] static extern string LG_ChampLire(string nom);
        [DllImport("__Internal")] static extern void LG_ChampCacher(string nom);
        [DllImport("__Internal")] static extern int LG_Garder(string cle, string valeur, int onglet);
        [DllImport("__Internal")] static extern string LG_Relire(string cle, int onglet);
        [DllImport("__Internal")] static extern float LG_Absence();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Demarrer()
        {
            // Sinon Unity garde pour lui toutes les touches, et les champs de la page restent vides.
            WebGLInput.captureAllKeyboardInput = false;
            LG_Demarrer();
        }
#else
        public static bool Active => false;

        static float LG_Densite() => 1f;
        static int LG_Tactile() => 0;
        static int LG_Masquages() => 0;
        static void LG_GarderAllume(int oui) { }
        static int LG_ChampPlacer(string nom, string valeur, int max, int majuscules, float x, float y, float l, float h) => 0;
        static int LG_CopierPlacer(string nom, string texte, float x, float y, float l, float h) => 0;
        static string LG_ChampLire(string nom) => "";
        static void LG_ChampCacher(string nom) { }
        static int LG_Garder(string cle, string valeur, int onglet) => 0;
        static string LG_Relire(string cle, int onglet) => "";
        static float LG_Absence() => 0f;
#endif

        static readonly Dictionary<string, int> champs = new Dictionary<string, int>();
        static Rect pageDefilante;
        static Vector2 ecran, coinZone, defilementZone;
        static int masquagesVus;
        static bool allume;

        /// <summary>
        /// Vrai pendant qu'une fenêtre est ouverte par-dessus la page : les champs du navigateur
        /// passeraient devant elle.
        /// </summary>
        public static bool ChampsCaches { get; set; }

        /// <summary>Vrai dans le navigateur d'un appareil à écran tactile (iPhone, iPad, Android).</summary>
        public static bool Tactile { get; } = LG_Tactile() == 1;

        /// <summary>Agrandissement de l'interface selon la densité de l'écran.</summary>
        public static float Zoom()
        {
            // Dans un navigateur, Screen.dpi ne décrit pas le vrai téléphone.
            if (Active) return Mathf.Clamp(LG_Densite(), 1f, 3.5f);
            return Screen.dpi > 0 ? Mathf.Clamp(Screen.dpi / 150f, 1f, 3.5f) : 1f;
        }

        /// <summary>Safari éteint l'écran tout seul : la page demande à rester allumée pendant la partie.</summary>
        public static void GarderAllume(bool oui)
        {
            if (oui == allume) return;
            allume = oui;
            LG_GarderAllume(oui ? 1 : 0);
        }

        /// <summary>
        /// Garde un texte sur cet appareil (vide = l'effacer). Dans un navigateur, PlayerPrefs s'écrit avec retard : une
        /// page fermée brusquement perdrait les derniers gestes. Le stockage de la page, lui, est immédiat.
        /// </summary>
        public static void Garder(string cle, string valeur)
        {
            if (LG_Garder(cle, valeur, 0) == 1) return;
            if (valeur.Length == 0) PlayerPrefs.DeleteKey(cle);
            else PlayerPrefs.SetString(cle, valeur);
            PlayerPrefs.Save();
        }

        public static string Relire(string cle)
        {
            var valeur = LG_Relire(cle, 0);
            return string.IsNullOrEmpty(valeur) ? PlayerPrefs.GetString(cle, "") : valeur;
        }

        const string CleOnglet = "LoupGarou.Onglet";
        static string marque;

        /// <summary>
        /// Ce que cet onglet était en train de faire (vide = rien). Safari recharge souvent une page mise de côté : la
        /// marque survit à ce rechargement, mais pas à la fermeture de l'onglet.
        /// </summary>
        public static string Marque
        {
            get => Active ? marque ??= LG_Relire(CleOnglet, 1) ?? "" : "";
            set
            {
                if (!Active || value == Marque) return;
                marque = value;
                LG_Garder(CleOnglet, value, 1);
            }
        }

        /// <summary>Le joueur ou le MJ revient sur la page : durée de son absence en secondes, une seule fois. Sinon 0.</summary>
        public static float Absence() => LG_Absence();

        /// <summary>Vrai une fois après que la page a été cachée (téléphone verrouillé, autre onglet).</summary>
        public static bool VientDEtreCachee()
        {
            int n = LG_Masquages();
            if (n == masquagesVus) return false;
            masquagesVus = n;
            return true;
        }

        /// <summary>
        /// À appeler dans OnGUI juste après BeginScrollView : taille de l'écran, coin de la zone
        /// (BeginArea) et défilement, tous en unités de l'interface.
        /// </summary>
        public static void DebutZone(float largeur, float hauteur, Vector2 coin, Vector2 defilement)
        {
            ecran = new Vector2(largeur, hauteur);
            coinZone = coin;
            defilementZone = defilement;
        }

        /// <summary>À appeler juste après EndScrollView, pour retenir où la page défilante est posée.</summary>
        public static void FinZone()
        {
            if (Active && Event.current.type == EventType.Repaint) pageDefilante = GUILayoutUtility.GetLastRect();
        }

        /// <summary>À appeler dans Update : retire les champs qui ne sont plus à l'écran.</summary>
        public static void Actualiser()
        {
            if (!Active) return;
            foreach (var nom in champs.Where(c => c.Value < Time.frameCount - 2).Select(c => c.Key).ToList())
            {
                LG_ChampCacher(nom);
                champs.Remove(nom);
            }
        }

        /// <summary>Comme GUILayout.TextField, avec un clavier qui s'ouvre aussi dans Safari.</summary>
        public static string Champ(string nom, string valeur, int max, GUIStyle style, bool majuscules = false)
        {
            if (!Active) return GUILayout.TextField(valeur, max, style);

            var place = GUILayoutUtility.GetRect(new GUIContent(" "), style, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return valeur;
            style.Draw(place, valeur, false, false, false, false);
            if (!Placer(nom, place, out var r)) return valeur;
            return LG_ChampPlacer(nom, valeur, max, majuscules ? 1 : 0,
                    r.x / ecran.x, r.y / ecran.y, r.width / ecran.x, r.height / ecran.y) == 1
                ? LG_ChampLire(nom) : valeur;
        }

        /// <summary>
        /// Rend une zone tactile pour copier un texte ; à l'appelant de dessiner l'icône. Renvoie vrai si le
        /// texte vient d'être copié, faux si la copie a échoué, null s'il ne s'est rien passé.
        /// Safari n'autorise la copie que pendant le toucher d'un élément de la page : un vrai bouton,
        /// invisible, est donc posé sur l'icône.
        /// </summary>
        public static bool? Copier(string nom, string texte, Rect place)
        {
            if (!Active)
            {
                if (!GUI.Button(place, GUIContent.none, GUIStyle.none)) return null;
                GUIUtility.systemCopyBuffer = texte;
                return true;
            }
            if (Event.current.type != EventType.Repaint || !Placer(nom, place, out var r)) return null;
            int resultat = LG_CopierPlacer(nom, texte, r.x / ecran.x, r.y / ecran.y, r.width / ecran.x, r.height / ecran.y);
            return resultat == 0 ? (bool?)null : resultat == 1;
        }

        /// <summary>Où poser un élément de la page sur ce dessin. Faux s'il ne doit pas être touché maintenant.</summary>
        static bool Placer(string nom, Rect place, out Rect r)
        {
            r = SurEcran(place, coinZone, pageDefilante.position, defilementZone);
            if (ChampsCaches) return false;
            // Un champ sorti de la page par défilement ne se touche plus.
            const float marge = 1f;
            float haut = coinZone.y + pageDefilante.yMin, bas = coinZone.y + pageDefilante.yMax;
            if (r.yMin < haut - marge || r.yMax > bas + marge) return false;
            champs[nom] = Time.frameCount;
            return true;
        }

        /// <summary>
        /// Place d'un champ sur l'écran, en unités de l'interface. On l'additionne nous-mêmes :
        /// avec GUIUtility.GUIToScreenPoint, les champs réagissaient au-dessus de leur dessin (iPhone et PC).
        /// </summary>
        internal static Rect SurEcran(Rect place, Vector2 coin, Vector2 page, Vector2 defilement) =>
            new Rect(coin + page - defilement + place.position, place.size);
    }
}
