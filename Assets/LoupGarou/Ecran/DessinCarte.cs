using UnityEngine;

namespace LoupGarou.Ecran
{
    /// <summary>
    /// Dessin provisoire d'une carte (nom, type, texte), commun au MJ et aux joueurs.
    /// Les vraies images viendront à l'étape « visuels ».
    /// </summary>
    static class DessinCarte
    {
        /// <summary>Largeur d'une carte divisée par sa hauteur.</summary>
        public const float Proportion = 0.7f;

        static readonly Color Papier = new Color(0.97f, 0.94f, 0.86f);
        static readonly Color Encre = new Color(0.15f, 0.12f, 0.1f);
        static readonly Color Bleu = new Color(0.25f, 0.35f, 0.6f);
        static readonly Color Mauve = new Color(0.55f, 0.3f, 0.5f);
        static readonly Color Nuit = new Color(0.13f, 0.15f, 0.27f);

        public static void Fond(Rect zone, Color couleur)
        {
            var avant = GUI.color;
            GUI.color = couleur;
            GUI.DrawTexture(zone, Texture2D.whiteTexture);
            GUI.color = avant;
        }

        public static void Face(Rect cadre, string etiquette, string nom, string texte, bool perdue = false)
        {
            float l = cadre.width, h = cadre.height, bord = l * 0.035f, marge = l * 0.08f;
            Fond(cadre, etiquette == "Pouvoir" ? Mauve : Bleu);
            Fond(new Rect(cadre.x + bord, cadre.y + bord, l - 2 * bord, h - 2 * bord), Papier);

            float x = cadre.x + marge, large = l - 2 * marge;
            Texte(new Rect(x, cadre.y + h * 0.07f, large, h * 0.1f), etiquette.ToUpperInvariant(), l / 14, Encre);
            Texte(new Rect(x, cadre.y + h * 0.19f, large, h * 0.28f), nom, l / 7, Encre, true);
            Texte(new Rect(x, cadre.y + h * 0.49f, large, h * (perdue ? 0.33f : 0.44f)), texte, l / 13, Encre);
            if (!perdue) return;
            var bandeau = new Rect(cadre.x, cadre.y + h * 0.84f, l, h * 0.1f);
            Fond(bandeau, new Color(0.65f, 0.15f, 0.15f));
            Texte(bandeau, "PERDUE", l / 13, Color.white, true);
        }

        /// <summary>Le même dos pour tous les joueurs : il ne doit rien laisser deviner.</summary>
        public static void Dos(Rect cadre, string etiquette)
        {
            float l = cadre.width, h = cadre.height, bord = Mathf.Min(l, h) * 0.05f;
            Fond(cadre, Papier);
            Fond(new Rect(cadre.x + bord, cadre.y + bord, l - 2 * bord, h - 2 * bord), Nuit);
            var dedans = new Rect(cadre.x + 2 * bord, cadre.y, l - 4 * bord, h);
            float taille = Mathf.Min(l / 9, h / 4);
            Texte(new Rect(dedans.x, cadre.y + h * 0.15f, dedans.width, h * 0.4f), etiquette, taille, Color.white, true);
            Texte(new Rect(dedans.x, cadre.y + h * 0.55f, dedans.width, h * 0.3f), "Touche pour voir", taille * 0.7f, Color.white);
        }

        /// <summary>Texte centré, dont la taille diminue si besoin pour tenir dans la zone.</summary>
        public static void Texte(Rect zone, string texte, float taille, Color couleur, bool gras = false)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                fontStyle = gras ? FontStyle.Bold : FontStyle.Normal,
                fontSize = Mathf.Max(8, Mathf.RoundToInt(taille)),
                padding = new RectOffset(0, 0, 0, 0),
            };
            style.normal.textColor = style.hover.textColor = couleur;
            var contenu = new GUIContent(texte);
            while (style.fontSize > 8 && (style.CalcHeight(contenu, zone.width) > zone.height || MotTropLong(style, texte, zone.width)))
                style.fontSize--;
            GUI.Label(zone, contenu, style);
        }

        /// <summary>Unity couperait un long mot (« Gourgandine ») en plein milieu.</summary>
        static bool MotTropLong(GUIStyle style, string texte, float largeur)
        {
            foreach (var mot in texte.Split(' ', '\n'))
            {
                style.wordWrap = false;
                bool trop = style.CalcSize(new GUIContent(mot)).x > largeur;
                style.wordWrap = true;
                if (trop) return true;
            }
            return false;
        }
    }
}
