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
        public static readonly Color Ocre = new Color32(0xdb, 0xa2, 0x3a, 0xff);
        public static readonly Color Vert = new Color32(0x22, 0x60, 0x5c, 0xff);
        static readonly Color Brun = new Color32(0x3a, 0x2e, 0x28, 0xff);
        static readonly Color BrunClair = new Color32(0x55, 0x43, 0x38, 0xff);

        static readonly Dictionary<string, Texture2D> images = new Dictionary<string, Texture2D>();
        static GUISkin peau;
        static GUIStyle principal;

        public static Font PoliceTitre { get; private set; }
        public static Font PoliceTexte { get; private set; }
        public static Font PoliceGrasse { get; private set; }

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
            GUI.color = new Color(lumiere, lumiere, lumiere);
            GUI.DrawTexture(zone, image, ScaleMode.ScaleAndCrop);
            GUI.color = avant;
        }

        static void Preparer()
        {
            if (peau != null) return;
            PoliceTitre = Resources.Load<Font>("LoupGarou/Polices/Titre");
            PoliceTexte = Resources.Load<Font>("LoupGarou/Polices/Texte");
            PoliceGrasse = Resources.Load<Font>("LoupGarou/Polices/TexteGras");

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

        /// <summary>Un rectangle plein avec un bord de 2 points, étirable.</summary>
        static Texture2D Bloc(Color fond, Color bord) =>
            Dessiner(8, (x, y) => x < 2 || y < 2 || x > 5 || y > 5 ? bord : fond);

        /// <summary>La case à cocher : en haut à gauche, le reste est transparent.</summary>
        static Texture2D Case(bool cochee) => Dessiner(24, (x, y) =>
        {
            int bas = 23 - y; // Unity compte les lignes depuis le bas
            if (x > 21 || bas > 21) return Color.clear;
            if (x < 2 || bas < 2 || x > 19 || bas > 19) return Creme;
            return cochee && x > 4 && bas > 4 && x < 17 && bas < 17 ? Orange : Noir;
        });

        static Texture2D Dessiner(int cote, System.Func<int, int, Color> couleur)
        {
            var image = new Texture2D(cote, cote, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            for (int y = 0; y < cote; y++)
                for (int x = 0; x < cote; x++) image.SetPixel(x, y, couleur(x, y));
            image.Apply();
            return image;
        }
    }
}
