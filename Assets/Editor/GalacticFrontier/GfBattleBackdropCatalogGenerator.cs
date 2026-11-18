using System.Collections.Generic;
using System.Text;
using Assets.Resources.Scripts.UI.Nexus;
using Assets.Resources.Scripts.World.Domain;
using UnityEditor;
using UnityEngine;

namespace GalacticFrontier.EditorTools
{
    /// <summary>
    /// Creates Resources/Ui/BattleBackdropCatalog.asset with the six region rows, or adds any missing
    /// region rows to an existing catalog without touching tuned values (tint, dim override, overrides).
    /// Also reports which background sprites load (missing ones fall back to Background2 at runtime).
    /// </summary>
    public static class GfBattleBackdropCatalogGenerator
    {
        const string AssetPath = "Assets/Resources/Ui/BattleBackdropCatalog.asset";

        [MenuItem("Galactic Frontier/UI/Ensure Battle Backdrop Catalog")]
        public static void EnsureAsset()
        {
            Ensure();
            Debug.Log(Report());
        }

        public static BattleBackdropCatalog Ensure()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BattleBackdropCatalog>(AssetPath);
            if (catalog == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources/Ui"))
                    AssetDatabase.CreateFolder("Assets/Resources", "Ui");
                catalog = ScriptableObject.CreateInstance<BattleBackdropCatalog>();
                catalog.ResetToDefaults();
                AssetDatabase.CreateAsset(catalog, AssetPath);
            }
            else
            {
                catalog.regions ??= new List<BattleBackdropCatalog.Entry>();
                foreach (var e in BattleBackdropRules.DefaultRegionEntries())
                {
                    if (catalog.regions.Exists(r => r != null && r.key == e.Key))
                        continue;
                    catalog.regions.Add(new BattleBackdropCatalog.Entry { key = e.Key, resourcePath = e.ResourcePath });
                }
                if (string.IsNullOrEmpty(catalog.defaultResourcePath))
                    catalog.defaultResourcePath = BattleBackdropRules.DefaultResourcePath;
                EditorUtility.SetDirty(catalog);
            }

            AssetDatabase.SaveAssets();
            BattleBackdropCatalog.ClearCache();
            return catalog;
        }

        /// <summary>One line per row: key → path, found / missing (→ Background2), dim override.</summary>
        public static string Report()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BattleBackdropCatalog>(AssetPath);
            if (catalog == null)
                return "BattleBackdropCatalog missing at " + AssetPath;
            var sb = new StringBuilder("BattleBackdropCatalog:\n");
            void Row(BattleBackdropCatalog.Entry e, string kind)
            {
                bool found = UnityEngine.Resources.Load<Sprite>(e.resourcePath) != null;
                sb.Append($"  [{kind}] {e.key} -> {e.resourcePath} : {(found ? "ok" : "MISSING (Background2)")}");
                sb.Append(e.overrideDim ? $" dim={e.dim:0.00}" : " dim=player");
                if (!string.IsNullOrEmpty(e.bossResourcePath))
                    sb.Append(" boss=" + e.bossResourcePath);
                sb.Append('\n');
            }
            foreach (var e in catalog.regions)
                if (e != null) Row(e, "region");
            foreach (var e in catalog.encounterOverrides)
                if (e != null) Row(e, "encounter");
            return sb.ToString();
        }
    }
}
