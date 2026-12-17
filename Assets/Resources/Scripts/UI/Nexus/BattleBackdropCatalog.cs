using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.World.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Battle background per region (outer, mining, convoy, rift, abyss, anchor), optional per-encounter
    /// overrides, optional boss art, ambient tint, and an optional dim override (off = use the player's
    /// Settings → 战斗画面 value). Lives at Resources/Ui/BattleBackdropCatalog; rules in
    /// <see cref="BattleBackdropRules"/>. Missing art always falls back to Background2.
    /// </summary>
    [CreateAssetMenu(menuName = "Galactic Frontier/Battle Backdrop Catalog", fileName = "BattleBackdropCatalog")]
    public sealed class BattleBackdropCatalog : ScriptableObject
    {
        public const string ResourcePath = "Ui/BattleBackdropCatalog";

        [Serializable]
        public sealed class Entry
        {
            [Tooltip("Region key (outer, mining, convoy, rift, abyss, anchor) or, for overrides, an encounter id.")]
            public string key = "";

            [Tooltip("Resources path without extension, e.g. Images/Backgrounds/Battle/bg_battle_outer.")]
            public string resourcePath = "";

            [Tooltip("Optional boss-fight art for this region. Empty = same as resourcePath.")]
            public string bossResourcePath = "";

            [Tooltip("Optional colour wash over the art. Alpha 0 = none.")]
            public Color ambientTint = new Color(0f, 0f, 0f, 0f);

            [Tooltip("Off = use the player's dim setting (default). On = force the dim below.")]
            public bool overrideDim;

            [Range(0f, 1f)]
            public float dim = 0.4f;

            public BattleBackdropEntry ToRule()
            {
                return new BattleBackdropEntry
                {
                    Key = key,
                    ResourcePath = resourcePath,
                    BossResourcePath = bossResourcePath,
                    TintR = ambientTint.r,
                    TintG = ambientTint.g,
                    TintB = ambientTint.b,
                    TintA = ambientTint.a,
                    DimOverride = overrideDim ? dim : (float?)null
                };
            }
        }

        [Tooltip("Used when no entry matches or its sprite is missing.")]
        public string defaultResourcePath = BattleBackdropRules.DefaultResourcePath;

        public List<Entry> regions = new List<Entry>();
        public List<Entry> encounterOverrides = new List<Entry>();

        /// <summary>Fills the six region rows from <see cref="BattleBackdropRules.DefaultRegionEntries"/>.</summary>
        public void ResetToDefaults()
        {
            defaultResourcePath = BattleBackdropRules.DefaultResourcePath;
            regions = new List<Entry>();
            foreach (var e in BattleBackdropRules.DefaultRegionEntries())
                regions.Add(FromRule(e));
            encounterOverrides ??= new List<Entry>();
        }

        /// <summary>A catalog row for a shipped default rule (keeps its dim override, if any).</summary>
        public static Entry FromRule(BattleBackdropEntry e) => new Entry
        {
            key = e.Key,
            resourcePath = e.ResourcePath,
            bossResourcePath = e.BossResourcePath ?? "",
            overrideDim = e.DimOverride.HasValue,
            dim = e.DimOverride ?? 0.4f
        };

        public List<BattleBackdropEntry> RegionRules() => Convert(regions);

        public List<BattleBackdropEntry> OverrideRules() => Convert(encounterOverrides);

        static List<BattleBackdropEntry> Convert(List<Entry> source)
        {
            var list = new List<BattleBackdropEntry>(source != null ? source.Count : 0);
            if (source == null)
                return list;
            foreach (var e in source)
            {
                if (e != null)
                    list.Add(e.ToRule());
            }
            return list;
        }

        static BattleBackdropCatalog cached;

        /// <summary>The Resources asset, or an in-memory default catalog when the asset is missing.</summary>
        public static BattleBackdropCatalog Load()
        {
            if (cached != null)
                return cached;
            cached = UnityEngine.Resources.Load<BattleBackdropCatalog>(ResourcePath);
            if (cached == null)
            {
                cached = CreateInstance<BattleBackdropCatalog>();
                cached.hideFlags = HideFlags.DontSave;
                cached.ResetToDefaults();
            }
            return cached;
        }

        public static void ClearCache() => cached = null;
    }
}
