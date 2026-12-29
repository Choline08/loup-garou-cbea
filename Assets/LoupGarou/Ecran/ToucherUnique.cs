using LoupGarou.Salon;
using UnityEngine;

namespace LoupGarou.Ecran
{
    /// <summary>
    /// À appeler au début de chaque OnGUI, avant de changer GUI.matrix : un toucher n'agit alors qu'une fois.
    /// Commun à tous les écrans, car le double peut arriver quand l'écran suivant est déjà affiché.
    /// </summary>
    static class ToucherUnique
    {
        static readonly AntiRebond filtre = new AntiRebond();

        public static void Filtrer()
        {
            // Avec une vraie souris, il n'y a pas de double : rien ne doit ralentir les clics.
            if (!PageWeb.Tactile) return;
            var e = Event.current;
            var doigt = e.mousePosition;
            float t = Time.realtimeSinceStartup;
            if (e.type == EventType.MouseDown && !filtre.Poser(t, doigt.x, doigt.y, Mathf.Min(Screen.width, Screen.height) * 0.06f)
                || e.type == EventType.MouseUp && !filtre.Lever(t, doigt.x, doigt.y)) e.Use();
        }
    }
}
