using System;
using System.Collections.Generic;
using System.Text;

namespace Assets.Resources.Scripts.World.Domain
{
    /// <summary>
    /// Validates Frontier VII sector map + campaign shape against map-levels design contracts
    /// (doc 20 §2.2 / §17, doc 23 kind mix for seeded universe).
    /// </summary>
    public static class MapDesignValidator
    {
        public sealed class Issue
        {
            public string Code;
            public string TargetId;
            public string Message;
        }

        public sealed class Report
        {
            public readonly List<Issue> Issues = new List<Issue>();
            public bool Ok => Issues.Count == 0;

            public string ToMarkdown()
            {
                var sb = new StringBuilder();
                sb.AppendLine("# Map design validation");
                sb.AppendLine();
                sb.AppendLine(Ok ? "**PASS**" : $"**FAIL** — {Issues.Count} issue(s).");
                sb.AppendLine();
                foreach (var i in Issues)
                {
                    sb.Append("- `").Append(i.Code).Append("` @ `").Append(i.TargetId).Append("`: ")
                        .Append(i.Message).AppendLine();
                }

                return sb.ToString();
            }
        }

        /// <summary>Expected stage totals per region (doc 20 §17.3 applied to Frontier VII).</summary>
        public static readonly IReadOnlyDictionary<string, (int Min, int Max)> StageCountBand =
            new Dictionary<string, (int, int)>
            {
                [WorldConstants.OuterBeltId] = (6, 6),
                [WorldConstants.MiningSpurId] = (6, 6),
                [WorldConstants.QuantumRiftId] = (7, 8),
                [WorldConstants.AbyssalEdgeId] = (7, 8),
                [WorldConstants.ConvoyLaneId] = (7, 8),
                [WorldConstants.FrontierBossId] = (8, 10)
            };

        public static Report Validate(int universeSeed = 0)
        {
            var report = new Report();
            ValidateSectorBodies(report);
            ValidatePoiCoverage(report);
            ValidateCampaigns(report);
            ValidateRegionChain(report);
            ValidateUniverseSeed(report, universeSeed);
            return report;
        }

        private static void ValidateSectorBodies(Report report)
        {
            var seenRegions = new HashSet<string>();
            foreach (var body in SectorMapCatalog.Bodies)
            {
                if (body == null || body.regionIds == null) continue;
                foreach (var regionId in body.regionIds)
                {
                    if (string.IsNullOrEmpty(regionId)) continue;
                    if (!seenRegions.Add(regionId))
                    {
                        Add(report, "duplicate_region_body", regionId,
                            "Region is attached to more than one combat body.");
                    }

                    if (RegionCatalog.Get(regionId) == null)
                    {
                        Add(report, "unknown_region", regionId,
                            "Body references unknown region.");
                    }
                }
            }

            foreach (var region in RegionCatalog.All)
            {
                if (region == null) continue;
                if (SectorMapCatalog.FindByRegion(region.regionId) == null)
                {
                    Add(report, "region_without_body", region.regionId,
                        "Region has no combat body on the sector map.");
                }
            }
        }

        private static void ValidatePoiCoverage(Report report)
        {
            int shop = 0, belt = 0, evt = 0, relic = 0, wormhole = 0, npc = 0;
            var anchors = new HashSet<string>();
            foreach (var poi in SectorMapCatalog.PointsOfInterest)
            {
                if (poi == null) continue;
                switch (poi.bodyType)
                {
                    case StellarBodyType.Shop: shop++; break;
                    case StellarBodyType.Belt: belt++; break;
                    case StellarBodyType.Event: evt++; break;
                    case StellarBodyType.Relic: relic++; break;
                    case StellarBodyType.Wormhole: wormhole++; break;
                    case StellarBodyType.Npc: npc++; break;
                }

                var anchor = SectorMapCatalog.FindPoiAnchorBodyId(poi.bodyId);
                if (string.IsNullOrEmpty(anchor))
                {
                    Add(report, "poi_unanchored", poi.bodyId,
                        "POI has no attachment lane to a combat body.");
                }
                else
                {
                    anchors.Add(anchor);
                }
            }

            if (shop < 1) Add(report, "missing_poi_shop", "poi", "Need ≥1 Shop POI.");
            if (belt < 1) Add(report, "missing_poi_belt", "poi", "Need ≥1 Belt (resource) POI.");
            if (evt < 1) Add(report, "missing_poi_event", "poi", "Need ≥1 Event POI.");
            if (relic < 1) Add(report, "missing_poi_relic", "poi", "Need ≥1 Relic POI.");
            if (wormhole < 1) Add(report, "missing_poi_wormhole", "poi", "Need ≥1 Wormhole POI.");
            if (npc < 1) Add(report, "missing_poi_npc", "poi", "Need ≥1 Npc POI.");

            // Early / mid progression anchors should each offer at least one side choice.
            RequireAnchor(report, anchors, "body_outer_haven", "outer");
            RequireAnchor(report, anchors, "body_mining_spur", "mining");
            RequireAnchor(report, anchors, "body_convoy_lane", "convoy");
            RequireAnchor(report, anchors, "body_quantum_rift", "rift");
            RequireAnchor(report, anchors, "body_abyssal_edge", "abyss");
        }

        private static void RequireAnchor(Report report, HashSet<string> anchors, string bodyId, string label)
        {
            if (!anchors.Contains(bodyId))
            {
                Add(report, "anchor_without_poi", bodyId,
                    $"Combat anchor '{label}' has no attached POI — no side choice after beacon.");
            }
        }

        private static void ValidateCampaigns(Report report)
        {
            foreach (var region in RegionCatalog.All)
            {
                if (region == null) continue;
                var campaign = NodeCampaignCatalog.Get(region.regionId);
                if (campaign == null || campaign.StageCount <= 0)
                {
                    Add(report, "missing_campaign", region.regionId, "No node campaign stages.");
                    continue;
                }

                if (StageCountBand.TryGetValue(region.regionId, out var band))
                {
                    if (campaign.StageCount < band.Min || campaign.StageCount > band.Max)
                    {
                        Add(report, "stage_count_band", region.regionId,
                            $"StageCount {campaign.StageCount} outside [{band.Min},{band.Max}].");
                    }
                }

                int elite = 0, boss = 0;
                for (int i = 0; i < campaign.stages.Length; i++)
                {
                    var stage = campaign.stages[i];
                    if (stage == null) continue;
                    switch (stage.stageType)
                    {
                        case BattleStageType.Elite: elite++; break;
                        case BattleStageType.Boss: boss++; break;
                    }
                }

                if (elite < 1)
                    Add(report, "missing_elite", region.regionId, "Campaign needs ≥1 Elite stage.");
                if (boss < 1)
                    Add(report, "missing_boss", region.regionId, "Campaign needs ≥1 Boss stage.");

                // Tip power uses stage-type ratios (Boss tip can sit below Elite tip); curve
                // ownership stays with EncounterBattleSim / cards-enemies, not map topology.
            }
        }

        private static void ValidateRegionChain(Report report)
        {
            // Real fork after Outer: Mining / Convoy / Rift in parallel; Abyss merges Mining|Rift;
            // Frontier merges Abyss|Convoy (prereqAny).
            ExpectPrereq(report, WorldConstants.MiningSpurId, WorldConstants.OuterBeltId, any: false);
            ExpectPrereq(report, WorldConstants.ConvoyLaneId, WorldConstants.OuterBeltId, any: false);
            ExpectPrereq(report, WorldConstants.QuantumRiftId, WorldConstants.OuterBeltId, any: false);

            var abyss = RegionCatalog.Get(WorldConstants.AbyssalEdgeId);
            if (abyss == null)
                Add(report, "missing_region", WorldConstants.AbyssalEdgeId, "Expected region missing from catalog.");
            else
            {
                if (!abyss.prereqAny)
                    Add(report, "prereq_fork", abyss.regionId, "Abyss should use prereqAny (Mining|Rift merge).");
                if (!HasPrereq(abyss, WorldConstants.MiningSpurId) || !HasPrereq(abyss, WorldConstants.QuantumRiftId))
                    Add(report, "prereq_fork", abyss.regionId, "Abyss should list Mining and Rift as OR prereqs.");
            }

            var anchor = RegionCatalog.Get(WorldConstants.FrontierBossId);
            if (anchor == null)
                Add(report, "missing_region", WorldConstants.FrontierBossId, "Expected region missing from catalog.");
            else
            {
                if (!anchor.prereqAny)
                    Add(report, "prereq_fork", anchor.regionId, "Anchor should use prereqAny (Abyss|Convoy merge).");
                if (!HasPrereq(anchor, WorldConstants.AbyssalEdgeId) || !HasPrereq(anchor, WorldConstants.ConvoyLaneId))
                    Add(report, "prereq_fork", anchor.regionId, "Anchor should list Abyss and Convoy as OR prereqs.");
            }
        }

        private static void ExpectPrereq(Report report, string regionId, string expectedPrereq, bool any)
        {
            var cfg = RegionCatalog.Get(regionId);
            if (cfg == null)
            {
                Add(report, "missing_region", regionId, "Expected region missing from catalog.");
                return;
            }

            if (cfg.prereqAny != any)
                Add(report, "prereq_fork", regionId, any ? "Expected prereqAny." : "Expected all-prereq (not Any).");
            if (!HasPrereq(cfg, expectedPrereq))
                Add(report, "prereq_fork", regionId, $"Expected prereq '{expectedPrereq}' after Outer fork.");
        }

        private static bool HasPrereq(RegionConfig cfg, string id)
        {
            if (cfg?.prereqRegionIds == null) return false;
            foreach (var p in cfg.prereqRegionIds)
                if (p == id) return true;
            return false;
        }

        private static void ValidateUniverseSeed(Report report, int seed)
        {
            if (seed == 0)
                seed = UniverseSeedUtil.DefaultServerSeed ^ UniverseSeedUtil.DefaultSeasonId;

            var universe = UniverseGenerator.Generate(seed);
            if (universe?.validation == null || !universe.validation.isValid)
            {
                var msg = universe?.validation?.issues == null || universe.validation.issues.Count == 0
                    ? "Universe validation failed."
                    : universe.validation.issues[0].code + ": " + universe.validation.issues[0].message;
                Add(report, "universe_invalid", "seed:" + seed, msg);
            }
        }

        private static void Add(Report report, string code, string target, string message)
        {
            report.Issues.Add(new Issue { Code = code, TargetId = target ?? "", Message = message });
        }
    }
}
