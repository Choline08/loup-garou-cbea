using System.Collections.Generic;
using UnityEngine;

namespace LoupGarou.Ecran
{
    /// <summary>
    /// L'habillage commun à tous les écrans : couleurs, polices, images et boutons.
    /// Tout est chargé depuis Resources/LoupGarou : aucun réglage dans l'éditeur.
    /// </summary>
    static class Theme
    {
        public static readonly Color Noir = new Color32(0x15, 0x11, 0x0f, 0xff);
        public static readonly Color Creme = new Color32(0xef, 0xe6, 0xc8, 0xff);
        public static readonly Color Orange = new Color32(0xf0, 0x59, 0x2b, 0xff);
        public static readonly Color Rouge = new Color32(0x8f, 0x2a, 0x31, 0xff);
        /// <summary>Pour du texte sur fond sombre : le rouge de l'interface y serait illisible.</summary>
        public static readonly Color RougeVif = new Color32(0xff, 0x5c, 0x50, 0xff);
        public static readonly Color Ocre = new Color32(0xdb, 0xa2, 0x3a, 0xff);
        public static readonly Color Vert = new Color32(0x22, 0x60, 0x5c, 0xff);
        /// <summary>Les fonds des trois encarts du matin, chez le MJ : la nuit, ce qui se révèle, la journée.</summary>
        public static readonly Color FondNuit = new Color32(0x1d, 0x26, 0x44, 0xff);
        public static readonly Color FondMatin = new Color32(0x5a, 0x3a, 0x12, 0xff);
        public static readonly Color FondJour = new Color32(0x1c, 0x3d, 0x37, 0xff);
        public static readonly Color Brun = new Color32(0x3a, 0x2e, 0x28, 0xff);
        static readonly Color BrunClair = new Color32(0x55, 0x43, 0x38, 0xff);

        static readonly Dictionary<string, Texture2D> images = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Texture2D> grises = new Dictionary<string, Texture2D>();
        static GUISkin peau;
        static GUIStyle principal;
        static readonly Dictionary<Color, Texture2D> unis = new Dictionary<Color, Texture2D>();
        static Texture2D dechirure, rond, copier, cadenasOuvert, cadenasFerme;

        public static Font PoliceTitre { get; private set; }
        public static Font PoliceTexte { get; private set; }
        public static Font PoliceGrasse { get; private set; }
        public static Font PoliceItalique { get; private set; }

        /// <summary>Le bouton de l'action attendue, en orange.</summary>
        public static GUIStyle Principal { get { Preparer(); return principal; } }

        /// <summary>
        /// À chaque Play, on relit les images : Unity peut garder les champs statiques d'un essai à l'autre,
        /// et une image ajoutée entre-temps ne serait pas vue.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier()
        {
            images.Clear();
            grises.Clear();
            unis.Clear();
            peau = null;
        }

        /// <summary>À appeler au début de chaque OnGUI.</summary>
        public static void Appliquer()
        {
            Preparer();
            GUI.skin = peau;
        }

        /// <summary>
        /// L'image d'une carte (null si elle n'existe pas). Une image du même nom placée dans
        /// Resources/LoupGarou/CartesPerso remplace celle de l'application.
        /// </summary>
        public static Texture2D ImageCarte(string id) => Image("CartesPerso/" + id) ?? Image("Cartes/" + id);

        /// <summary>L'image d'une carte en noir et blanc, ou null si PreparerGrise ne l'a pas encore faite.</summary>
        public static Texture2D ImageGrise(string id) => grises.TryGetValue(id, out var image) ? image : null;

        /// <summary>
        /// Fabrique l'image en noir et blanc d'une carte perdue, une seule fois. À appeler dans Update,
        /// pas pendant OnGUI : la copie passe par la carte graphique.
        /// </summary>
        public static void PreparerGrise(string id)
        {
            if (grises.TryGetValue(id, out var faite) && faite != null) return;
            var source = ImageCarte(id);
            if (source == null) return;
            // Les images du projet ne se lisent pas directement : on en fait d'abord une copie lisible.
            var copie = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var avant = RenderTexture.active;
            Graphics.Blit(source, copie);
            RenderTexture.active = copie;
            var grise = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            grise.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            RenderTexture.active = avant;
            RenderTexture.ReleaseTemporary(copie);

            var points = grise.GetPixels32();
            for (int i = 0; i < points.Length; i++)
            {
                var p = points[i];
                byte g = (byte)((p.r * 77 + p.g * 150 + p.b * 29) >> 8);
                points[i] = new Color32(g, g, g, p.a);
            }
            grise.SetPixels32(points);
            // L'image part sur la carte graphique, sans garder de double en mémoire.
            grise.Apply(false, true);
            grises[id] = grise;
        }

        /// <summary>
        /// À employer pour toute couleur donnée à GUI.color. Dans un projet Unity en couleurs « Linear », elle
        /// est éclaircie à l'affichage : sans cette conversion, le noir sort gris et le rouge sort rose.
        /// </summary>
        public static Color Teinte(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;

        /// <summary>La même couleur, vidée de sa teinte (gris : 0 intacte, 1 entièrement grise).</summary>
        public static Color Griser(Color c, float gris)
        {
            float g = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            return Color.Lerp(c, new Color(g, g, g, c.a), gris);
        }

        /// <summary>Une image de Resources/LoupGarou, ou null si elle n'existe pas.</summary>
        public static Texture2D Image(string nom)
        {
            // Une image déchargée par Unity est « égale à null » : on la recharge.
            if (images.TryGetValue(nom, out var image) && (ReferenceEquals(image, null) || image != null)) return image;
            image = Resources.Load<Texture2D>("LoupGarou/" + nom);
            if (image == null) image = null;
            images[nom] = image;
            return image;
        }

        /// <summary>Remplit la zone avec un décor, sans le déformer.</summary>
        public static void Decor(Rect zone, string nom, Color secours, float lumiere = 1f)
        {
            DessinCarte.Fond(zone, secours);
            var image = Image(nom);
            if (image == null) return;
            var avant = GUI.color;
            GUI.color = Teinte(new Color(lumiere, lumiere, lumiere));
            GUI.DrawTexture(zone, image, ScaleMode.ScaleAndCrop);
            GUI.color = avant;
        }

        /// <summary>
        /// Le village endormi, en plusieurs couches pour que la lune se lève derrière les maisons.
        /// lune : 0 cachée, 1 en haut du ciel.
        /// </summary>
        public static void VillageLaNuit(Rect zone, float lumiere, float opacite, float lune)
        {
            DessinCarte.Fond(zone, new Color(0, 0, 0, opacite));
            var avant = GUI.color;
            GUI.color = Teinte(new Color(lumiere, lumiere, lumiere, opacite));

            var ciel = Image("fond-nuit");
            if (ciel != null) GUI.DrawTexture(zone, ciel, ScaleMode.ScaleAndCrop);

            // Tout se mesure sur la hauteur de l'écran : la scène reste entière sur un écran large.
            float h = zone.height, l = h / 2, gauche = zone.center.x - l / 2;
            float montee = 1 - (1 - lune) * (1 - lune);
            float cote = h * 0.176f;
            // Tant qu'elle n'est pas levée, on ne la dessine pas : elle se verrait à travers le village pendant le fondu.
            if (lune > 0) Couche("lune", new Rect(gauche + l * 0.293f - cote / 2, zone.y + h * Mathf.Lerp(0.93f, 0.205f, montee) - cote / 2, cote, cote));
            Couche("nuages", new Rect(gauche, zone.y + h * 0.125f, l * 0.625f, h * 0.15625f));

            // Le village se répète, une fois sur deux en miroir, jusqu'aux bords.
            var village = Image("village-nuit");
            int cotes = Mathf.CeilToInt((zone.width / l - 1) / 2);
            for (int i = -cotes; village != null && i <= cotes; i++)
                GUI.DrawTextureWithTexCoords(new Rect(gauche + i * l, zone.y + h / 2, l, h / 2), village,
                    i % 2 == 0 ? new Rect(0, 0, 1, 1) : new Rect(1, 0, -1, 1));
            GUI.color = avant;
        }

        static void Couche(string nom, Rect zone)
        {
            var image = Image(nom);
            if (image != null) GUI.DrawTexture(zone, image, ScaleMode.StretchToFill);
        }

        /// <summary>Une fente verticale en zigzag, noire, aux bords de papier crème ; transparente autour.</summary>
        public static Texture2D Dechirure
        {
            get
            {
                if (dechirure != null) return dechirure;
                float Zigzag(float y, float pas, int graine)
                {
                    float Point(int n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f + graine) * 43758.55f, 1) - 0.5f;
                    int i = Mathf.FloorToInt(y / pas);
                    return Mathf.Lerp(Point(i), Point(i + 1), y / pas - i);
                }
                var rien = new Color(Creme.r, Creme.g, Creme.b, 0);
                dechirure = Dessiner(128, 256, (x, y) =>
                {
                    float axe = 64 + 44 * Zigzag(y, 23, 1) + 14 * Zigzag(y, 7, 2);
                    float ecart = Mathf.Abs(x - axe), trou = 13 + 8 * Zigzag(y, 15, x < axe ? 3 : 4);
                    return ecart < trou ? Noir : ecart < trou + 7 + 5 * Zigzag(y, 5, x < axe ? 5 : 6) ? Creme : rien;
                });
                dechirure.filterMode = FilterMode.Bilinear;
                return dechirure;
            }
        }

        /// <summary>Un disque ocre au bord crème, pour le bouton (i).</summary>
        public static Texture2D Rond
        {
            get
            {
                if (rond != null) return rond;
                rond = Dessiner(96, 96, (x, y) =>
                {
                    float r = Mathf.Sqrt((x - 47.5f) * (x - 47.5f) + (y - 47.5f) * (y - 47.5f));
                    var c = r < 41 ? Ocre : Creme;
                    c.a = Mathf.Clamp01(47.5f - r);
                    return c;
                });
                rond.filterMode = FilterMode.Bilinear;
                return rond;
            }
        }

        /// <summary>Deux feuilles l'une sur l'autre : le signe habituel de « copier ».</summary>
        public static Texture2D Copier
        {
            get
            {
                if (copier != null) return copier;
                // Les lignes sont comptées depuis le bas : la feuille de devant est en bas à gauche.
                bool Dans(int x, int y, int x0, int y0, int retrait) =>
                    x >= x0 + retrait && x < x0 + 44 - retrait && y >= y0 + retrait && y < y0 + 52 - retrait;
                copier = Dessiner(72, 80, (x, y) =>
                    Dans(x, y, 4, 4, 0) ? (Dans(x, y, 4, 4, 6) ? Noir : Creme)
                    : Dans(x, y, 0, 0, 0) || !Dans(x, y, 22, 22, 0) || Dans(x, y, 22, 22, 6) ? Color.clear : Creme);
                copier.filterMode = FilterMode.Bilinear;
                return copier;
            }
        }

        /// <summary>Un cadenas blanc sur fond transparent, à colorer avec GUI.color.</summary>
        public static Texture2D Cadenas(bool ferme)
        {
            var image = ferme ? cadenasFerme : cadenasOuvert;
            if (image != null) return image;
            // Les lignes sont comptées depuis le bas. Ouvert, l'anse est levée et ne tient plus que d'un côté.
            float centre = ferme ? 58 : 72;
            image = Dessiner(96, 104, (x, y) =>
            {
                float Bord(float distance) => Mathf.Clamp01(distance + 0.5f);
                float cx = Mathf.Abs(x - 47.5f);
                float coinX = Mathf.Max(cx - 32, 0), coinY = Mathf.Max(Mathf.Abs(y - 27) - 19, 0);
                float corps = Bord(8 - Mathf.Sqrt(coinX * coinX + coinY * coinY));
                float trou = Mathf.Max(Bord(7 - Mathf.Sqrt(cx * cx + (y - 32) * (y - 32))), y > 14 && y < 32 ? Bord(3 - cx) : 0);
                float anse = 0;
                if (y >= centre) anse = Bord(5.5f - Mathf.Abs(Mathf.Sqrt(cx * cx + (y - centre) * (y - centre)) - 22));
                else if (y > (ferme || x < 48 ? 50 : 64)) anse = Bord(5.5f - Mathf.Abs(cx - 22));
                return new Color(1, 1, 1, Mathf.Max(corps * (1 - trou), anse));
            });
            image.filterMode = FilterMode.Bilinear;
            if (ferme) cadenasFerme = image;
            else cadenasOuvert = image;
            return image;
        }

        static void Preparer()
        {
            if (peau != null) return;
            PoliceTitre = Resources.Load<Font>("LoupGarou/Polices/Titre");
            PoliceTexte = Resources.Load<Font>("LoupGarou/Polices/Texte");
            PoliceGrasse = Resources.Load<Font>("LoupGarou/Polices/TexteGras");
            PoliceItalique = Resources.Load<Font>("LoupGarou/Polices/TexteItalique");

            GUI.skin = null; // repart de l'apparence d'origine de Unity
            peau = Object.Instantiate(GUI.skin);
            peau.hideFlags = HideFlags.HideAndDontSave;
            if (PoliceTexte != null) peau.font = PoliceTexte;

            var s = peau.label;
            s.fontSize = 18;
            s.wordWrap = true;
            Couleur(s, Creme);

            s = peau.button;
            s.font = PoliceGrasse;
            s.fontSize = 18;
            s.wordWrap = true;
            s.padding = new RectOffset(10, 10, 7, 7);
            Boite(s, Bloc(Brun, BrunClair), Creme);
            // Un choix sélectionné (onglet, joueur désigné) est en ocre.
            var choisi = Bloc(Ocre, Creme);
            foreach (var etat in new[] { s.onNormal, s.onHover, s.onActive, s.onFocused }) Etat(etat, choisi, Noir);
            Etat(s.active, choisi, Noir);

            principal = new GUIStyle(s) { fontSize = 20 };
            Boite(principal, Bloc(Orange, Creme), Noir);
            Etat(principal.active, choisi, Noir);

            s = peau.box;
            s.fontSize = 18;
            s.padding = new RectOffset(10, 10, 8, 8);
            Boite(s, Bloc(new Color32(0x26, 0x1e, 0x1a, 0xff), BrunClair), Creme);

            s = peau.textField;
            s.fontSize = 18;
            s.padding = new RectOffset(8, 8, 7, 7);
            Boite(s, Bloc(Creme, Ocre), Noir);
            peau.settings.cursorColor = Noir;
            peau.settings.selectionColor = Ocre;

            s = peau.toggle;
            s.fontSize = 18;
            s.wordWrap = true;
            s.border = new RectOffset(22, 1, 22, 1);
            s.padding = new RectOffset(28, 4, 0, 6);
            s.overflow = new RectOffset(0, 0, 0, 0);
            s.contentOffset = Vector2.zero;
            var vide = Case(false);
            var cochee = Case(true);
            foreach (var etat in new[] { s.normal, s.hover, s.active, s.focused }) Etat(etat, vide, Creme);
            foreach (var etat in new[] { s.onNormal, s.onHover, s.onActive, s.onFocused }) Etat(etat, cochee, Ocre);
        }

        public static void Couleur(GUIStyle style, Color couleur)
        {
            foreach (var etat in new[] { style.normal, style.hover, style.active, style.focused }) etat.textColor = couleur;
        }

        static void Boite(GUIStyle style, Texture2D fond, Color texte)
        {
            style.border = new RectOffset(3, 3, 3, 3);
            foreach (var etat in new[] { style.normal, style.hover, style.active, style.focused }) Etat(etat, fond, texte);
        }

        static void Etat(GUIStyleState etat, Texture2D fond, Color texte)
        {
            etat.background = fond;
#if UNITY_EDITOR
            // N'existe que dans l'éditeur : versions haute définition du fond d'origine, à retirer.
            etat.scaledBackgrounds = new Texture2D[0];
#endif
            etat.textColor = texte;
        }

        /// <summary>Un fond d'une seule couleur, pour un encart dont la hauteur suit son contenu.</summary>
        public static Texture2D Uni(Color couleur)
        {
            if (!unis.TryGetValue(couleur, out var fond) || fond == null)
                unis[couleur] = fond = Dessiner(4, 4, (x, y) => couleur);
            return fond;
        }

        /// <summary>Un rectangle plein avec un bord de 2 points, étirable.</summary>
        static Texture2D Bloc(Color fond, Color bord) =>
            Dessiner(8, 8, (x, y) => x < 2 || y < 2 || x > 5 || y > 5 ? bord : fond);

        /// <summary>La case à cocher : en haut à gauche, le reste est transparent.</summary>
        static Texture2D Case(bool cochee) => Dessiner(24, 24, (x, y) =>
        {
            int bas = 23 - y; // Unity compte les lignes depuis le bas
            if (x > 21 || bas > 21) return Color.clear;
            if (x < 2 || bas < 2 || x > 19 || bas > 19) return Creme;
            return cochee && x > 4 && bas > 4 && x < 17 && bas < 17 ? Orange : Noir;
        });

        static Texture2D Dessiner(int largeur, int hauteur, System.Func<int, int, Color> couleur)
        {
            var image = new Texture2D(largeur, hauteur, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            for (int y = 0; y < hauteur; y++)
                for (int x = 0; x < largeur; x++) image.SetPixel(x, y, couleur(x, y));
            image.Apply();
            return image;
        }
    }
}
