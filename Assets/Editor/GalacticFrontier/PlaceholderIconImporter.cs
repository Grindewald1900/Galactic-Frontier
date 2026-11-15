using UnityEditor;
using UnityEngine;

namespace GalacticFrontier.Editor
{
    /// <summary>Force Placeholder PNGs to Sprite (64×64) so Resources.Load&lt;Sprite&gt; works.</summary>
    public sealed class PlaceholderIconImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (assetPath == null)
                return;
            bool art = assetPath.Replace('\\', '/').Contains("/Art/Placeholder/");
            bool res = assetPath.Replace('\\', '/').Contains("/Resources/Images/Placeholder/");
            if (!art && !res)
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            // Full-screen chrome plates (starfield) vs 64px icon tiles.
            bool fullPlate = assetPath.Replace('\\', '/').EndsWith("/ui_starfield.png");
            importer.maxTextureSize = fullPlate ? 2048 : 64;
        }

        [MenuItem("Galactic Frontier/UI/Reimport Placeholder Icons")]
        static void ReimportAll()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[]
            {
                "Assets/Art/Placeholder",
                "Assets/Resources/Images/Placeholder"
            });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }
    }
}
