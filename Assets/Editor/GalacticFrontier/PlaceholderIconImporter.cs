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
            var path = assetPath.Replace('\\', '/');
            bool art = path.Contains("/Art/Placeholder/");
            bool resPh = path.Contains("/Resources/Images/Placeholder/");
            bool chars = path.Contains("/Resources/Images/Cards/Characters/");
            bool cardArt = path.Contains("/Resources/Images/Cards/Art/");
            if (!art && !resPh && !chars && !cardArt)
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;

            string file = System.IO.Path.GetFileName(path);
            bool fullPlate = file.StartsWith("ui_starfield") || file.StartsWith("bg_");
            bool portrait = file.StartsWith("enemy_") || path.Contains("/Generated/portrait/");
            bool verticalCard = file.StartsWith("card_") || path.Contains("/Cards/Art/") || path.Contains("/Generated/card-art/");
            if (fullPlate)
                importer.maxTextureSize = 2048;
            else if (portrait || verticalCard)
                importer.maxTextureSize = 1024;
            else
                importer.maxTextureSize = 64;
        }

        [MenuItem("Galactic Frontier/UI/Reimport Placeholder Icons")]
        static void ReimportAll()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[]
            {
                "Assets/Art/Placeholder",
                "Assets/Resources/Images/Placeholder",
                "Assets/Resources/Images/Cards/Characters",
                "Assets/Resources/Images/Cards/Art"
            });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }
    }
}
