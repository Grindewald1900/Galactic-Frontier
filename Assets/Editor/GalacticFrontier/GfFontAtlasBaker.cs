using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace GalacticFrontier.EditorTools
{
    /// <summary>
    /// Bakes static TMP SDF atlases from the UI charset subsets (Tools/gf-font-subset → Assets/Resources/Fonts/Subsets).
    /// Output: Assets/Resources/Fonts/TMP/*.asset (atlas + material as sub-assets). NotoSansSC Medium gets Bold as
    /// its weight-700 typeface, so FontStyles.Bold uses the real Bold face instead of a synthetic one.
    /// Re-run after the charset changes: Galactic Frontier/UI/Bake Static Font Atlases.
    /// </summary>
    public static class GfFontAtlasBaker
    {
        public const string OutDir = "Assets/Resources/Fonts/TMP";
        public const string CharsetPath = "Tools/gf-font-subset/out/charset.txt";
        const string SubsetDir = "Assets/Resources/Fonts/Subsets";

        struct Spec
        {
            public string Source, Name, Shader;
            public int Point, Padding, Size;
            public Spec(string source, string name, int point, int padding, int size, string shader)
            {
                Source = source; Name = name; Point = point; Padding = padding; Size = size; Shader = shader;
            }
        }

        static readonly Spec[] Specs =
        {
            new Spec("NotoSansSC-Medium.subset.otf", "NotoSansSC-Medium SDF", 40, 5, 2048, "TextMeshPro/Mobile/Distance Field"),
            new Spec("NotoSansSC-Bold.subset.otf", "NotoSansSC-Bold SDF", 40, 5, 2048, "TextMeshPro/Mobile/Distance Field"),
            // Display faces: larger padding so the banner's outline + underlay glow have room.
            new Spec("SmileySans-Oblique.subset.ttf", "SmileySans-Oblique SDF", 56, 9, 2048, "TextMeshPro/Distance Field"),
            new Spec("Orbitron-ExtraBold.subset.ttf", "Orbitron-ExtraBold SDF", 56, 9, 1024, "TextMeshPro/Distance Field"),
        };

        [MenuItem("Galactic Frontier/UI/Bake Static Font Atlases")]
        public static void BakeMenu() => Debug.Log(BakeAll());

        public static string BakeAll()
        {
            if (!File.Exists(CharsetPath))
                return "FAIL charset missing: " + CharsetPath;
            string charset = LoadCharset(File.ReadAllText(CharsetPath, Encoding.UTF8));
            EnsureFolder(OutDir);
            var report = new StringBuilder();
            report.Append("charset=").Append(charset.Length).Append('\n');
            var baked = new Dictionary<string, TMP_FontAsset>();
            foreach (var spec in Specs)
            {
                var asset = Bake(spec, charset, out string line);
                report.Append(line).Append('\n');
                if (asset != null)
                    baked[spec.Name] = asset;
            }

            if (baked.TryGetValue("NotoSansSC-Medium SDF", out var medium) && baked.TryGetValue("NotoSansSC-Bold SDF", out var bold))
            {
                var table = medium.fontWeightTable;
                table[7].regularTypeface = bold; // array returned by reference
                EditorUtility.SetDirty(medium);
                report.Append("Medium weight[700] -> Bold\n");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return report.ToString();
        }

        /// <summary>Unique non-control characters, in file order, plus space.</summary>
        public static string LoadCharset(string raw)
        {
            var seen = new HashSet<char>();
            var sb = new StringBuilder();
            foreach (var c in " " + raw)
            {
                if (char.IsControl(c) || c == '\uFEFF' || !seen.Add(c))
                    continue;
                sb.Append(c);
            }
            return sb.ToString();
        }

        static TMP_FontAsset Bake(Spec spec, string charset, out string line)
        {
            string src = SubsetDir + "/" + spec.Source;
            var font = AssetDatabase.LoadAssetAtPath<Font>(src);
            if (font == null)
            {
                line = "FAIL " + spec.Name + ": missing " + src;
                return null;
            }

            var asset = TMP_FontAsset.CreateFontAsset(
                font, spec.Point, spec.Padding, GlyphRenderMode.SDFAA, spec.Size, spec.Size,
                AtlasPopulationMode.Dynamic, true);
            if (asset == null)
            {
                line = "FAIL " + spec.Name + ": CreateFontAsset returned null";
                return null;
            }
            asset.name = spec.Name;
            asset.TryAddCharacters(charset, out string missing);
            asset.atlasPopulationMode = AtlasPopulationMode.Static;

            var shader = Shader.Find(spec.Shader);
            if (shader != null && asset.material != null)
                asset.material.shader = shader;

            string path = OutDir + "/" + spec.Name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
            var textures = asset.atlasTextures ?? new Texture2D[0];
            for (int i = 0; i < textures.Length; i++)
            {
                if (textures[i] == null)
                    continue;
                textures[i].name = spec.Name + " Atlas" + (i == 0 ? "" : " " + i);
                AssetDatabase.AddObjectToAsset(textures[i], asset);
            }
            if (asset.material != null)
            {
                asset.material.name = spec.Name + " Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }
            EditorUtility.SetDirty(asset);

            int missingCount = string.IsNullOrEmpty(missing) ? 0 : missing.Length;
            line = spec.Name + ": glyphs=" + asset.characterTable.Count + " atlases=" + textures.Length
                + " size=" + spec.Size + " missing=" + missingCount
                + (missingCount > 0 && missingCount <= 40 ? " [" + missing + "]" : "");
            return asset;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
