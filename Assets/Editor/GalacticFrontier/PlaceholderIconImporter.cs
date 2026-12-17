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
            string file = System.IO.Path.GetFileName(path);
            bool art = path.Contains("/Art/Placeholder/");
            bool resPh = path.Contains("/Resources/Images/Placeholder/");
            // Cards/Characters also holds hand-made player portraits (Asra_01, Sernia_01, ...).
            // Only the generated enemy_* placeholder portraits there are managed by this importer;
            // never touch hand-made art (it keeps its own max size / sprite mode from its .meta).
            bool enemyChars = path.Contains("/Resources/Images/Cards/Characters/") && file.StartsWith("enemy_");
            if (!art && !resPh && !enemyChars)
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;

            bool fullPlate = file.StartsWith("ui_starfield") || file.StartsWith("bg_");
            bool portrait = file.StartsWith("enemy_") || path.Contains("/Generated/portrait/");
            bool verticalCard = file.StartsWith("card_") || path.Contains("/Generated/card-art/");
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
                "Assets/Resources/Images/Cards/Characters"
            });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("/Cards/Characters/") && !System.IO.Path.GetFileName(path).StartsWith("enemy_"))
                    continue;
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }
    }
}
