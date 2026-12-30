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
            GUI.color = Theme.Teinte(couleur);
            GUI.DrawTexture(zone, Texture2D.whiteTexture);
            GUI.color = avant;
        }

        public static void Face(Rect cadre, string id, string etiquette, string nom, string texte)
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
        }

        /// <summary>
        /// La face d'une grande carte sur le téléphone du joueur : l'image et le nom d'abord, pour être lus
        /// de l'autre côté de la table ; « Race » ou « Pouvoir » en petit dans un coin.
        /// </summary>
        static void GrandeFace(Rect cadre, CarteJoueur carte, float perte)
        {
            // Une fois déchirée, la carte perdue devient entièrement grise.
            float gris = Doux((perte - 0.6f) / 0.4f);
            var papier = Color.Lerp(Theme.Creme, new Color(0.62f, 0.62f, 0.62f), gris);
            var encre = Color.Lerp(Theme.Noir, new Color(0.27f, 0.27f, 0.27f), gris);

            float h = cadre.height, bord = h * 0.014f, dedans = cadre.width - 2 * bord;
            Fond(cadre, encre);
            Fond(new Rect(cadre.x + bord, cadre.y + bord, dedans, h - 2 * bord), papier);
            var image = new Rect(cadre.x + bord, cadre.y + bord, dedans, h * 0.6f);
            Image(image, carte.Id);
            var grise = gris > 0 ? Theme.ImageGrise(carte.Id) : null;
            if (grise != null)
            {
                var avant = GUI.color;
                GUI.color = new Color(1, 1, 1, gris);
                GUI.DrawTexture(image, grise, ScaleMode.ScaleAndCrop);
                GUI.color = avant;
            }
            var mention = new Rect(image.x, image.y, h * 0.2f, h * 0.065f);
            Fond(mention, Theme.Griser(carte.Etiquette == "Pouvoir" ? Theme.Vert : Theme.Rouge, gris));
            Texte(mention, carte.Etiquette.ToUpperInvariant(), h * 0.05f, Theme.Griser(Theme.Creme, gris), true);

            float x = cadre.x + h * 0.03f, large = cadre.width - h * 0.06f;
            Titre(new Rect(x, image.yMax, large, h * 0.19f), carte.Nom, h * 0.18f, encre);
            Texte(new Rect(x, image.yMax + h * 0.19f, large, h * 0.18f), carte.Texte, h * 0.058f, encre);
            Dechirer(image, new Rect(cadre.x, image.center.y - h * 0.07f, cadre.width, h * 0.14f), h * 0.75f, perte, gris);
        }

        /// <summary>L'image se déchire, puis le tampon « PERDUE » s'y pose (perte : 0 intacte, 1 déchirée).</summary>
        static void Dechirer(Rect image, Rect marque, float l, float perte, float gris)
        {
            if (perte <= 0) return;

            Fond(image, new Color(0.07f, 0.07f, 0.07f, 0.45f * Doux(perte)));
            // L'image se déchire de haut en bas, et la fente s'élargit.
            float descente = Doux(perte / 0.7f), fente = l * 0.3f * (0.35f + 0.65f * Doux(perte));
            // Le bord crème de la fente est refroidi pour paraître gris.
            var teinte = GUI.color;
            GUI.color = Theme.Teinte(Color.Lerp(Color.white, new Color(0.7f, 0.73f, 0.84f), gris));
            GUI.DrawTextureWithTexCoords(new Rect(image.center.x - fente / 2, image.y, fente, image.height * descente),
                Theme.Dechirure, new Rect(0, 1 - descente, 1, descente));
            GUI.color = teinte;

            float tampon = Doux((perte - 0.6f) / 0.4f);
            if (tampon <= 0) return;
            var avant = Agrandir(marque.center, 1, 0.3f + 0.7f * tampon);
            Fond(marque, new Color(0.2f, 0.2f, 0.2f));
            Texte(marque, "PERDUE", l * 0.12f, new Color(0.88f, 0.88f, 0.88f), true);
            GUI.matrix = avant;
        }

        /// <summary>
        /// La carte d'un joueur pendant qu'elle se retourne (face : 0 de dos, 1 de face) puis,
        /// si elle est perdue, pendant qu'elle se déchire (perte : 0 intacte, 1 déchirée).
        /// </summary>
        public static void Retournee(Rect cadre, CarteJoueur carte, float face, float perte, bool verrouillee)
        {
            // Au milieu du mouvement, la carte est vue par la tranche : on change alors de côté.
            face = Doux(face);
            float largeur = Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(face * Mathf.PI)));
            if (perte > 0) cadre.x += Mathf.Sin(perte * 45) * (1 - perte) * cadre.width * 0.025f;
            var avant = Agrandir(cadre.center, largeur, 1);
            if (face > 0.5f) GrandeFace(cadre, carte, perte);
            else Dos(cadre, carte.Etiquette, verrouillee);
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
        static void Dos(Rect cadre, string etiquette, bool verrouillee)
        {
            float h = cadre.height, cote = Mathf.Min(cadre.width * 0.98f, h * 0.84f);
            Fond(cadre, Theme.Noir);
            Image(new Rect(cadre.center.x - cote / 2, cadre.y + (h * 0.85f - cote) / 2, cote, cote), "dos");
            Titre(new Rect(cadre.x, cadre.y + h * 0.85f, cadre.width, h * 0.085f), etiquette, h * 0.08f, Theme.Creme);
            Texte(new Rect(cadre.x, cadre.y + h * 0.935f, cadre.width, h * 0.05f), verrouillee ? "Verrouillée" : "Touche pour voir", h * 0.042f, Theme.Ocre);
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
