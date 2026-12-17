using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.World.Domain
{
    /// <summary>One backdrop row: a region key (outer, mining…) or an encounter id for overrides.</summary>
    public struct BattleBackdropEntry
    {
        public string Key;
        public string ResourcePath;
        /// <summary>Optional boss-only art for the region; empty = use <see cref="ResourcePath"/>.</summary>
        public string BossResourcePath;
        /// <summary>Optional ambient tint over the art (alpha 0 = none).</summary>
        public float TintR, TintG, TintB, TintA;
        /// <summary>Optional dim override in [0,1]; null = use the player's setting.</summary>
        public float? DimOverride;
    }

    public enum BattleBackdropSource
    {
        EncounterOverride,
        RegionBoss,
        Region,
        Default
    }

    public struct BattleBackdropResult
    {
        public string ResourcePath;
        public BattleBackdropSource Source;
        public string RegionKey;
        public float TintR, TintG, TintB, TintA;
        public float? DimOverride;
        /// <summary>Only the default ship art (Background2) gets the astronaut veil.</summary>
        public bool UseFigureVeil => Source == BattleBackdropSource.Default;
        public bool HasTint => TintA > 0.001f;
    }

    /// <summary>
    /// Per-region battle backgrounds: encounter override → region boss art (boss fights) → region → Background2.
    /// Any step whose sprite is missing falls through to the next. Region keys reuse <see cref="RegionBackgroundRules"/>.
    /// </summary>
    public static class BattleBackdropRules
    {
        public const string BattleFolder = "Images/Backgrounds/Battle/";
        public const string FilePrefix = "bg_battle_";
        public const string DefaultResourcePath = "Images/Background/Background2";

        public static readonly string[] RegionKeys = { "outer", "mining", "convoy", "rift", "abyss", "anchor" };

        /// <summary>Resources path for a region key, e.g. outer → Images/Backgrounds/Battle/bg_battle_outer.</summary>
        public static string RegionResourcePath(string regionKey) =>
            BattleFolder + FilePrefix + (string.IsNullOrEmpty(regionKey) ? "outer" : regionKey);

        /// <summary>Region key for a battle: the encounter id wins when present, else the region id.</summary>
        public static string RegionKeyFor(string encounterId, string regionId)
        {
            var placeholderKey = !string.IsNullOrEmpty(encounterId)
                ? RegionBackgroundRules.KeyForEncounter(encounterId)
                : RegionBackgroundRules.KeyForRegion(regionId);
            return StripPrefix(placeholderKey);
        }

        static string StripPrefix(string placeholderKey)
        {
            if (string.IsNullOrEmpty(placeholderKey))
                return "outer";
            return placeholderKey.StartsWith("bg_", StringComparison.Ordinal)
                ? placeholderKey.Substring(3)
                : placeholderKey;
        }

        /// <summary>
        /// Boss fight test shared with the enemy card tier (EncounterPartyBuilder: boss → Tier A):
        /// the region overlay icon (bg_anchor…) only shows in these.
        /// </summary>
        public static bool IsBossEncounter(EncounterConfig encounter)
        {
            if (encounter == null)
                return false;
            return encounter.isBoss || EnemyTierRules.InferStageType(encounter) == BattleStageType.Boss;
        }

        /// <summary>Anchor art is the darkest of the six; at the player dim it goes near-black, so it ships lighter.</summary>
        public const float AnchorDimOverride = 0.30f;

        /// <summary>Shipped dim override per region (anchor 30%); null = follow the player's Settings dim.</summary>
        public static float? DefaultDimOverride(string regionKey) =>
            regionKey == "anchor" ? AnchorDimOverride : (float?)null;

        /// <summary>The catalog rows every build ships with (art paths, no tint; dim override only on anchor).</summary>
        public static List<BattleBackdropEntry> DefaultRegionEntries()
        {
            var list = new List<BattleBackdropEntry>(RegionKeys.Length);
            foreach (var key in RegionKeys)
                list.Add(new BattleBackdropEntry
                {
                    Key = key,
                    ResourcePath = RegionResourcePath(key),
                    BossResourcePath = "",
                    DimOverride = DefaultDimOverride(key)
                });
            return list;
        }

        /// <param name="exists">True when a sprite loads at the given Resources path.</param>
        public static BattleBackdropResult Resolve(
            IList<BattleBackdropEntry> regions,
            IList<BattleBackdropEntry> encounterOverrides,
            string encounterId,
            string regionId,
            bool isBoss,
            Func<string, bool> exists,
            string defaultPath = DefaultResourcePath)
        {
            string regionKey = RegionKeyFor(encounterId, regionId);
            Func<string, bool> has = p => !string.IsNullOrEmpty(p) && (exists == null || exists(p));

            if (!string.IsNullOrEmpty(encounterId) && TryFind(encounterOverrides, encounterId, out var over)
                && has(over.ResourcePath))
                return Make(over, over.ResourcePath, BattleBackdropSource.EncounterOverride, regionKey);

            if (TryFind(regions, regionKey, out var region))
            {
                if (isBoss && has(region.BossResourcePath))
                    return Make(region, region.BossResourcePath, BattleBackdropSource.RegionBoss, regionKey);
                if (has(region.ResourcePath))
                    return Make(region, region.ResourcePath, BattleBackdropSource.Region, regionKey);
            }

            return new BattleBackdropResult
            {
                ResourcePath = string.IsNullOrEmpty(defaultPath) ? DefaultResourcePath : defaultPath,
                Source = BattleBackdropSource.Default,
                RegionKey = regionKey
            };
        }

        static BattleBackdropResult Make(BattleBackdropEntry e, string path, BattleBackdropSource source, string regionKey)
        {
            return new BattleBackdropResult
            {
                ResourcePath = path,
                Source = source,
                RegionKey = regionKey,
                TintR = e.TintR,
                TintG = e.TintG,
                TintB = e.TintB,
                TintA = Math.Max(0f, Math.Min(1f, e.TintA)),
                DimOverride = e.DimOverride.HasValue ? Math.Max(0f, Math.Min(1f, e.DimOverride.Value)) : (float?)null
            };
        }

        static bool TryFind(IList<BattleBackdropEntry> list, string key, out BattleBackdropEntry found)
        {
            found = default;
            if (list == null || string.IsNullOrEmpty(key))
                return false;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    found = list[i];
                    return true;
                }
            }
            return false;
        }
    }
}
