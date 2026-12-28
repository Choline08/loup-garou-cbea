using UnityEditor;
using UnityEngine;

namespace LoupGarou.Editeur
{
    /// <summary>
    /// Règle toute seule l'importation des images de cartes (dossiers Cartes et CartesPerso) :
    /// rien à régler à la main dans l'Inspector.
    /// </summary>
    class ReglagesDesCartes : AssetPostprocessor
    {
        // À augmenter quand un réglage change : Unity réimporte alors les images.
        public override uint GetVersion() => 1;

        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/LoupGarou/Cartes")) return;
            var image = (TextureImporter)assetImporter;
            image.textureType = TextureImporterType.Default;
            image.alphaSource = TextureImporterAlphaSource.None;
            image.wrapMode = TextureWrapMode.Clamp;
            image.maxTextureSize = 1024;
            image.textureCompression = TextureImporterCompression.CompressedHQ;

            // Des copies réduites de l'image, pour que les vignettes du MJ soient nettes elles aussi.
            image.mipmapEnabled = true;
            image.filterMode = FilterMode.Trilinear;
            image.mipMapBias = -0.5f;
            // Sans cela, un niveau de qualité bas afficherait une copie réduite sur la grande carte.
            image.ignoreMipmapLimit = true;

            // Version Web : l'iPhone lit l'ASTC directement. Les autres formats y sont décompressés,
            // et prennent alors neuf fois plus de mémoire.
            var web = image.GetPlatformTextureSettings("WebGL");
            web.overridden = true;
            web.maxTextureSize = 1024;
            web.format = TextureImporterFormat.ASTC_6x6;
            web.compressionQuality = 100;
            image.SetPlatformTextureSettings(web);
        }
    }
}
