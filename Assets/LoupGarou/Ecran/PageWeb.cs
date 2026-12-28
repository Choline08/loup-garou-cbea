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
        [DllImport("__Internal")] static extern int LG_Masquages();
        [DllImport("__Internal")] static extern void LG_GarderAllume(int oui);
        [DllImport("__Internal")] static extern int LG_ChampPlacer(string nom, string valeur, int max, int majuscules,
            float x, float y, float l, float h);
        [DllImport("__Internal")] static extern string LG_ChampLire(string nom);
        [DllImport("__Internal")] static extern void LG_ChampCacher(string nom);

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
        static int LG_Masquages() => 0;
        static void LG_GarderAllume(int oui) { }
        static int LG_ChampPlacer(string nom, string valeur, int max, int majuscules, float x, float y, float l, float h) => 0;
        static string LG_ChampLire(string nom) => "";
        static void LG_ChampCacher(string nom) { }
#endif

        static readonly Dictionary<string, int> champs = new Dictionary<string, int>();
        static Rect zoneVisible = new Rect(0, 0, 1, 1);
        static Vector2 origine, unite;
        static float largeurEcran, hauteurEcran;
        static int masquagesVus;
        static bool allume;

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

        /// <summary>Vrai une fois après que la page a été cachée (téléphone verrouillé, autre onglet).</summary>
        public static bool VientDEtreCachee()
        {
            int n = LG_Masquages();
            if (n == masquagesVus) return false;
            masquagesVus = n;
            return true;
        }

        /// <summary>À appeler au début de OnGUI, juste après le réglage de GUI.matrix.</summary>
        public static void Debut(float largeur, float hauteur)
        {
            if (!Active || Event.current.type != EventType.Repaint) return;
            largeurEcran = largeur;
            hauteurEcran = hauteur;
            origine = GUIUtility.GUIToScreenPoint(Vector2.zero);
            unite = GUIUtility.GUIToScreenPoint(Vector2.one) - origine;
        }

        /// <summary>À appeler juste après EndScrollView : un champ sorti de la zone par défilement ne se touche plus.</summary>
        public static void ZoneDefilante()
        {
            if (Active && Event.current.type == EventType.Repaint) zoneVisible = Fraction(GUILayoutUtility.GetLastRect());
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

            var f = Fraction(place);
            const float marge = 0.002f;
            if (f.yMin < zoneVisible.yMin - marge || f.yMax > zoneVisible.yMax + marge) return valeur;
            champs[nom] = Time.frameCount;
            return LG_ChampPlacer(nom, valeur, max, majuscules ? 1 : 0, f.x, f.y, f.width, f.height) == 1
                ? LG_ChampLire(nom) : valeur;
        }

        /// <summary>Un rectangle de l'interface, en fractions de l'écran.</summary>
        static Rect Fraction(Rect r)
        {
            var a = GUIUtility.GUIToScreenPoint(r.min) - origine;
            var b = GUIUtility.GUIToScreenPoint(r.max) - origine;
            return Rect.MinMaxRect(a.x / unite.x / largeurEcran, a.y / unite.y / hauteurEcran,
                                   b.x / unite.x / largeurEcran, b.y / unite.y / hauteurEcran);
        }
    }
}
