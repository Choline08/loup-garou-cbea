using LoupGarou.Moteur;
using UnityEngine;

namespace LoupGarou.Ecran
{
    /// <summary>Dessin d'une carte (image, type, nom, texte), commun au MJ et aux joueurs.</summary>
    static class DessinCarte
    {
        /// <summary>Largeur d'une carte divisée par sa hauteur.</summary>
        public const float Proportion = 0.6f;

        public static void Fond(Rect zone, Color couleur)
        {
            var avant = GUI.color;
            GUI.color = couleur;
            GUI.DrawTexture(zone, Texture2D.whiteTexture);
            GUI.color = avant;
        }

        public static void Face(Rect cadre, string id, string etiquette, string nom, string texte, bool perdue = false)
        {
            float l = cadre.width, bord = l * 0.03f, dedans = l - 2 * bord;
            Fond(cadre, Theme.Noir);
            Fond(new Rect(cadre.x + bord, cadre.y + bord, dedans, cadre.height - 2 * bord), Theme.Creme);

            var bandeau = new Rect(cadre.x + bord, cadre.y + bord, dedans, l * 0.12f);
            Fond(bandeau, etiquette == "Pouvoir" ? Theme.Vert : Theme.Rouge);
            Texte(bandeau, etiquette.ToUpperInvariant(), l * 0.075f, Theme.Creme, true);

            var image = new Rect(bandeau.x, bandeau.yMax, dedans, dedans * 0.86f);
            Image(image, id);

            float x = cadre.x + l * 0.07f, large = l * 0.86f, y = image.yMax + l * 0.02f;
            Titre(new Rect(x, y, large, l * 0.17f), nom, l * 0.145f, Theme.Noir);
            y += l * 0.18f;
            Texte(new Rect(x, y, large, cadre.yMax - bord * 2 - y), texte, l * 0.085f, Theme.Noir);
            if (!perdue) return;

            Fond(image, new Color(0.08f, 0.07f, 0.06f, 0.6f));
            var marque = new Rect(cadre.x, image.center.y - l * 0.09f, l, l * 0.18f);
            Fond(marque, Theme.Rouge);
            Texte(marque, "PERDUE", l * 0.12f, Theme.Creme, true);
        }

        /// <summary>Le même dos pour tous les joueurs : il ne doit rien laisser deviner.</summary>
        public static void Dos(Rect cadre, string etiquette)
        {
            float l = cadre.width;
            Fond(cadre, Theme.Noir);
            float cote = l * 0.98f;
            Image(new Rect(cadre.x + (l - cote) / 2, cadre.y + l * 0.08f, cote, cote), "dos");
            float y = cadre.y + l * 1.12f;
            Titre(new Rect(cadre.x + l * 0.06f, y, l * 0.88f, l * 0.22f), etiquette, l * 0.17f, Theme.Creme);
            Texte(new Rect(cadre.x + l * 0.06f, y + l * 0.24f, l * 0.88f, l * 0.16f), "Touche pour voir", l * 0.095f, Theme.Ocre);
        }

        /// <summary>L'image seule d'une carte. Rien si elle manque : le nom et le texte suffisent pour jouer.</summary>
        public static void Image(Rect zone, string id)
        {
            var image = Theme.ImageCarte(id);
            if (image != null) GUI.DrawTexture(zone, image, ScaleMode.ScaleAndCrop);
        }

        /// <summary>La petite image d'une carte dans une ligne de l'écran du MJ.</summary>
        public static void Vignette(DefinitionCarte carte, float cote, bool perdue = false)
        {
            var zone = GUILayoutUtility.GetRect(cote, cote, GUILayout.Width(cote), GUILayout.Height(cote));
            if (carte == null) return;
            Image(zone, carte.Id);
            if (!perdue) return;
            Fond(zone, new Color(0.08f, 0.07f, 0.06f, 0.75f));
            Fond(new Rect(zone.x, zone.center.y - 2, zone.width, 4), Theme.Orange);
        }

        public static void Titre(Rect zone, string texte, float taille, Color couleur) =>
            Ecrire(zone, texte, taille, couleur, Theme.PoliceTitre);

        /// <summary>Texte centré, dont la taille diminue si besoin pour tenir dans la zone.</summary>
        public static void Texte(Rect zone, string texte, float taille, Color couleur, bool gras = false) =>
            Ecrire(zone, texte, taille, couleur, gras ? Theme.PoliceGrasse : Theme.PoliceTexte);

        static void Ecrire(Rect zone, string texte, float taille, Color couleur, Font police)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                font = police,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                fontSize = Mathf.Max(8, Mathf.RoundToInt(taille)),
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0),
            };
            Theme.Couleur(style, couleur);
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
