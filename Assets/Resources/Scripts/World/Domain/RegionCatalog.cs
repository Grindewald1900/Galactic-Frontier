using System.Collections.Generic;

namespace Assets.Resources.Scripts.World.Domain
{
    /// <summary>Static MVP region graph (systems/03 §4.1–4.4 + systems/11 P5.3).</summary>
    public static class RegionCatalog
    {
        private static List<RegionConfig> cached;

        public static IReadOnlyList<RegionConfig> All
        {
            get
            {
                CachedOrBuild();
                NodeCampaignCatalog.SyncRegionPower();
                return cached;
            }
        }

        internal static List<RegionConfig> CachedOrBuild()
        {
            cached ??= BuildDefaults();
            return cached;
        }

        public static RegionConfig Get(string regionId)
        {
            if (string.IsNullOrEmpty(regionId)) return null;
            foreach (var r in All)
            {
                if (r.regionId == regionId)
                    return r;
            }

            return null;
        }

        public static void ReplaceAll(List<RegionConfig> regions)
        {
            cached = regions ?? BuildDefaults();
        }

        public static List<RegionConfig> BuildDefaults()
        {
            return new List<RegionConfig>
            {
                // After Outer Belt: Mining / Convoy / Rift form a real fork (spatial lanes already
                // fan out from Outer Haven). Abyss / Frontier merge with prereqAny.
                Region(WorldConstants.OuterBeltId, 0, "Outer Belt", "外缘带",
                    "Clear the junk belt for your first scrap haul.", "清理航道垃圾带，取得第一桶金。",
                    FactionTags.FrontierGuard,
                    null, false, Gate(1, 0, 0, 0, 0, 0, 0, 0),
                    "enc_outer_main", "enc_outer_farm",
                    new[] { "node_outer_iron" },
                    "reward_outer_first", "reward_outer_repeat", "reward_outer_farm",
                    80, false),
                Region(WorldConstants.MiningSpurId, 1, "Mining Spur", "矿脉支线",
                    "Industry fork: crystal sand and fungal mats.", "工业分叉：晶砂与菌毯。",
                    FactionTags.FrontierGuard,
                    new[] { WorldConstants.OuterBeltId }, false, Gate(1, 1, 0, 0, 0, 1, 0, 0),
                    "enc_mining_main", "enc_mining_farm",
                    new[] { "node_spur_crystal", "node_spur_fungal" },
                    "reward_mining_first", "reward_mining_repeat", "reward_mining_farm",
                    120, false),
                Region(WorldConstants.ConvoyLaneId, 2, "Convoy Lane", "护航航道",
                    "Trade fork: logistics sprint beside the mining spur.", "贸易分叉：与矿脉并行的后勤航道。",
                    FactionTags.FrontierGuard,
                    // Parallel fork after Outer — cargo/scan/life flavored, not Abyss-tier.
                    new[] { WorldConstants.OuterBeltId }, false, Gate(2, 2, 1, 2, 0, 2, 1, 1),
                    "enc_convoy_main", "enc_convoy_farm",
                    new[] { "node_convoy_bio" },
                    "reward_convoy_first", "reward_convoy_repeat", "reward_convoy_farm",
                    180, false),
                Region(WorldConstants.QuantumRiftId, 3, "Quantum Rift", "量子裂隙",
                    "Rift fork: energy pressure and entropy fog.", "裂隙分叉：能源与熵雾加压。",
                    FactionTags.RiftSyndicate,
                    new[] { WorldConstants.OuterBeltId }, false, Gate(2, 2, 2, 1, 2, 1, 1, 1),
                    "enc_rift_main", "enc_rift_farm",
                    new[] { "node_rift_energy" },
                    "reward_rift_first", "reward_rift_repeat", "reward_rift_farm",
                    200, false),
                Region(WorldConstants.AbyssalEdgeId, 4, "Abyssal Edge", "深渊边界",
                    "Merge after Mining or Rift — high pressure combat.", "矿脉或裂隙任一路完成后汇合的高压战区。",
                    FactionTags.RiftSyndicate,
                    new[] { WorldConstants.MiningSpurId, WorldConstants.QuantumRiftId }, true,
                    Gate(3, 3, 2, 3, 3, 2, 2, 2),
                    "enc_abyss_main", "enc_abyss_farm",
                    new[] { "node_abyss_scrap" },
                    "reward_abyss_first", "reward_abyss_repeat", "reward_abyss_farm",
                    280, false),
                Region(WorldConstants.FrontierBossId, 5, "Frontier Anchor", "边境锚点",
                    "Sector apex — open after Abyss or Convoy.", "星域顶点：深渊或护航任一路后可挑战。",
                    FactionTags.RiftSyndicate,
                    new[] { WorldConstants.AbyssalEdgeId, WorldConstants.ConvoyLaneId }, true,
                    Gate(4, 4, 4, 4, 4, 3, 3, 3),
                    "enc_frontier_boss", "enc_frontier_farm",
                    System.Array.Empty<string>(),
                    "reward_boss_first", "reward_boss_repeat", "reward_frontier_farm",
                    450, true)
            };
        }

        private static RegionConfig Region(
            string id, int sort, string en, string zh, string blurbEn, string blurbZh, string faction,
            string[] prereq, bool prereqAny, ShipGate gate,
            string mainEnc, string farmEnc, string[] gatherNodes,
            string firstReward, string repeatReward, string farmReward,
            int power, bool boss) =>
            new RegionConfig
            {
                regionId = id,
                sectorId = WorldConstants.SectorId,
                sortOrder = sort,
                displayNameEn = en,
                displayNameZh = zh,
                blurbEn = blurbEn,
                blurbZh = blurbZh,
                factionTag = faction ?? "",
                prereqRegionIds = prereq ?? System.Array.Empty<string>(),
                prereqAny = prereqAny,
                shipGate = gate,
                mainEncounterId = mainEnc,
                farmEncounterId = farmEnc,
                gatherNodeIds = gatherNodes ?? System.Array.Empty<string>(),
                firstClearRewardId = firstReward,
                repeatClearRewardId = repeatReward,
                farmRewardId = farmReward,
                recommendedPower = power,
                bossRegion = boss
            };

        private static ShipGate Gate(
            int level, int range, int energy, int hull, int entropy, int cargo, int scan, int life) =>
            new ShipGate
            {
                level = level,
                range = range,
                energy = energy,
                hull = hull,
                entropyResist = entropy,
                cargo = cargo,
                scan = scan,
                lifeSupport = life
            };
    }
}
