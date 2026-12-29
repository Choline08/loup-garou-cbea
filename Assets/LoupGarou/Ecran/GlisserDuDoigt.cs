using UnityEngine;

namespace LoupGarou.Ecran
{
    /// <summary>
    /// Sur téléphone, glisser le doigt fait défiler la page. Le bouton sous le doigt est alors relâché
    /// sans être actionné : on peut faire défiler une page couverte de boutons.
    /// </summary>
    sealed class GlisserDuDoigt
    {
        const float Seuil = 10;

        float depart, dernier;
        bool pose, glisse;

        /// <summary>À appeler une fois par OnGUI, avant de dessiner. Renvoie de combien le doigt est descendu.</summary>
        public float Deplacement()
        {
            if (!Application.isMobilePlatform) return 0;
            var e = Event.current;
            // rawType : le toucher compte même si un bouton l'a déjà pris pour lui.
            switch (e.rawType)
            {
                case EventType.MouseDown:
                    depart = dernier = e.mousePosition.y;
                    pose = true;
                    glisse = false;
                    return 0;
                case EventType.MouseUp:
                    pose = false;
                    if (glisse) GUIUtility.hotControl = 0;
                    return 0;
                case EventType.MouseDrag when pose:
                    float y = e.mousePosition.y;
                    if (!glisse && Mathf.Abs(y - depart) < Seuil) return 0;
                    glisse = true;
                    GUIUtility.hotControl = 0;
                    float d = y - dernier;
                    dernier = y;
                    return d;
                default: return 0;
            }
        }
    }
}
