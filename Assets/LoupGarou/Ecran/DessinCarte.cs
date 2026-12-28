using LoupGarou.Moteur;
using LoupGarou.Salon;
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

        public static void Face(Rect cadre, string id, string etiquette, string nom, string texte, float perte = 0)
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
            Dechirer(image, new Rect(cadre.x, image.center.y - l * 0.09f, l, l * 0.18f), l, perte);
        }

        /// <summary>
        /// La carte en plein écran, sur un téléphone à l'horizontale : l'image à gauche, le nom en très gros
        /// à droite, pour être lue de l'autre côté de la table.
        /// </summary>
        public static void GrandeFace(Rect cadre, string id, string etiquette, string nom, string texte, string consigne, float perte = 0)
        {
            float h = cadre.height, cote = Mathf.Min(h, cadre.width * 0.5f);
            Fond(cadre, Theme.Creme);
            var image = new Rect(cadre.x, cadre.y, cote, h);
            Fond(image, Theme.Noir);
            Image(image, id);
            Fond(new Rect(image.xMax, cadre.y, h * 0.015f, h), Theme.Noir);

            var droite = new Rect(image.xMax + h * 0.015f, cadre.y, cadre.xMax - image.xMax - h * 0.015f, h);
            var bandeau = new Rect(droite.x, droite.y, droite.width, h * 0.15f);
            Fond(bandeau, etiquette == "Pouvoir" ? Theme.Vert : Theme.Rouge);
            Texte(bandeau, etiquette.ToUpperInvariant(), h * 0.09f, Theme.Creme, true);

            float x = droite.x + h * 0.04f, large = droite.width - h * 0.08f;
            Titre(new Rect(x, cadre.y + h * 0.17f, large, h * 0.42f), nom, h * 0.3f, Theme.Noir);
            Texte(new Rect(x, cadre.y + h * 0.6f, large, h * 0.28f), texte, h * 0.075f, Theme.Noir);
            Texte(new Rect(x, cadre.y + h * 0.89f, large, h * 0.09f), consigne, h * 0.05f, Theme.Rouge, true);
            Dechirer(image, new Rect(image.x, image.center.y - h * 0.1f, cote, h * 0.2f), cote, perte);
        }

        /// <summary>Le dos de la carte en plein écran, vu pendant qu'elle se retourne.</summary>
        static void GrandDos(Rect cadre, string etiquette)
        {
            float cote = Mathf.Min(cadre.height, cadre.width * 0.5f);
            Fond(cadre, Theme.Noir);
            Image(new Rect(cadre.x, cadre.center.y - cote / 2, cote, cote), "dos");
            Titre(new Rect(cadre.x + cote, cadre.y, cadre.width - cote, cadre.height), etiquette, cadre.height * 0.25f, Theme.Creme);
        }

        /// <summary>La carte en plein écran pendant qu'elle se retourne (face : 0 de dos, 1 de face).</summary>
        public static void GrandeRetournee(Rect cadre, CarteJoueur carte, float face, float perte)
        {
            face = Doux(face);
            var avant = Agrandir(cadre.center, Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(face * Mathf.PI))), 1);
            if (face > 0.5f)
                GrandeFace(cadre, carte.Id, carte.Etiquette, carte.Nom, carte.Texte,
                    carte.Perdue ? "Touche pour revenir" : "Touche pour cacher", perte);
            else GrandDos(cadre, carte.Etiquette);
            GUI.matrix = avant;
        }

        /// <summary>L'image se déchire, puis le tampon « PERDUE » s'y pose (perte : 0 intacte, 1 déchirée).</summary>
        static void Dechirer(Rect image, Rect marque, float l, float perte)
        {
            if (perte <= 0) return;

            Fond(image, new Color(0.08f, 0.07f, 0.06f, 0.6f * Doux(perte)));
            // L'image se déchire de haut en bas, et la fente s'élargit.
            float descente = Doux(perte / 0.7f), fente = l * 0.3f * (0.35f + 0.65f * Doux(perte));
            GUI.DrawTextureWithTexCoords(new Rect(image.center.x - fente / 2, image.y, fente, image.height * descente),
                Theme.Dechirure, new Rect(0, 1 - descente, 1, descente));

            float tampon = Doux((perte - 0.6f) / 0.4f);
            if (tampon <= 0) return;
            var avant = Agrandir(marque.center, 1, 0.3f + 0.7f * tampon);
            Fond(marque, Theme.Rouge);
            Texte(marque, "PERDUE", l * 0.12f, Theme.Creme, true);
            GUI.matrix = avant;
        }

        /// <summary>
        /// La carte d'un joueur pendant qu'elle se retourne (face : 0 de dos, 1 de face) puis,
        /// si elle est perdue, pendant qu'elle se déchire (perte : 0 intacte, 1 déchirée).
        /// </summary>
        public static void Retournee(Rect cadre, CarteJoueur carte, float face, float perte)
        {
            // Au milieu du mouvement, la carte est vue par la tranche : on change alors de côté.
            face = Doux(face);
            float largeur = Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(face * Mathf.PI)));
            if (perte > 0) cadre.x += Mathf.Sin(perte * 45) * (1 - perte) * cadre.width * 0.025f;
            var avant = Agrandir(cadre.center, largeur, 1);
            if (face > 0.5f) Face(cadre, carte.Id, carte.Etiquette, carte.Nom, carte.Texte, perte);
            else Dos(cadre, carte.Etiquette);
            GUI.matrix = avant;
        }

        /// <summary>Départ et arrivée en douceur, pour une valeur de 0 à 1.</summary>
        public static float Doux(float t) => Mathf.SmoothStep(0, 1, t);

        /// <summary>Étire ce qui sera dessiné ensuite autour d'un point. Renvoie la matrice à remettre après.</summary>
        static Matrix4x4 Agrandir(Vector2 centre, float x, float y)
        {
            var avant = GUI.matrix;
            GUI.matrix = avant * Matrix4x4.TRS(new Vector3(centre.x * (1 - x), centre.y * (1 - y), 0),
                Quaternion.identity, new Vector3(x, y, 1));
            return avant;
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
            var zone = GUILayoutUtility.GetRect(cote, cote, new GUIStyle { margin = new RectOffset(3, 3, 3, 3) }, GUILayout.Width(cote), GUILayout.Height(cote));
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
