using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Assets.Resources.Scripts.World.Domain
{
    /// <summary>
    /// Builds a Markdown overview (+ plot points for Editor PNG) of universe + Frontier VII maps.
    /// </summary>
    public static class MapOverviewReport
    {
        public sealed class PlotPoint
        {
            public string Id;
            public string Label;
            public float X;
            public float Y;
            public string Kind;
            public int Difficulty;
            public bool IsPoi;
        }

        public sealed class PlotEdge
        {
            public string FromId;
            public string ToId;
            public string Tag;
            public bool Risky;
        }

        public sealed class Result
        {
            public int Seed;
            public bool ValidationOk;
            public string Markdown;
            public readonly List<PlotPoint> UniversePoints = new List<PlotPoint>();
            public readonly List<PlotEdge> UniverseEdges = new List<PlotEdge>();
            public readonly List<PlotPoint> SectorPoints = new List<PlotPoint>();
            public readonly List<PlotEdge> SectorEdges = new List<PlotEdge>();
        }

        public static Result Build(int seed = 0)
        {
            if (seed == 0)
                seed = UniverseSeedUtil.DefaultServerSeed ^ UniverseSeedUtil.DefaultSeasonId;

            var universe = UniverseGenerator.Generate(seed);
            var design = MapDesignValidator.Validate(seed);
            var result = new Result
            {
                Seed = seed,
                ValidationOk = (universe.validation?.isValid ?? false) && design.Ok
            };

            FillUniversePlot(result, universe);
            FillSectorPlot(result);

            result.Markdown = BuildMarkdown(result, universe, design);
            return result;
        }

        private static void FillUniversePlot(Result result, GeneratedUniverse universe)
        {
            if (universe?.sectors == null) return;
            foreach (var s in universe.sectors)
            {
                if (s == null) continue;
                result.UniversePoints.Add(new PlotPoint
                {
                    Id = s.sectorId,
                    Label = string.IsNullOrEmpty(s.displayNameZh) ? s.displayNameEn : s.displayNameZh,
                    X = s.x,
                    Y = s.y,
                    Kind = s.kind.ToString(),
                    Difficulty = s.difficulty
                });
            }

            if (universe.routes == null) return;
            foreach (var r in universe.routes)
            {
                if (r == null) continue;
                result.UniverseEdges.Add(new PlotEdge
                {
                    FromId = r.fromId,
                    ToId = r.toId,
                    Tag = r.route.ToString(),
                    Risky = r.rift || r.wormhole
                });
            }
        }

        private static void FillSectorPlot(Result result)
        {
            foreach (var body in SectorMapCatalog.Bodies)
            {
                if (body == null) continue;
                result.SectorPoints.Add(new PlotPoint
                {
                    Id = body.bodyId,
                    Label = string.IsNullOrEmpty(body.displayNameZh) ? body.displayNameEn : body.displayNameZh,
                    X = body.x,
                    Y = body.y,
                    Kind = body.bodyType.ToString(),
                    Difficulty = body.recommendedExpeditionLv
                });
            }

            foreach (var poi in SectorMapCatalog.PointsOfInterest)
            {
                if (poi == null) continue;
                result.SectorPoints.Add(new PlotPoint
                {
                    Id = poi.bodyId,
                    Label = string.IsNullOrEmpty(poi.displayNameZh) ? poi.displayNameEn : poi.displayNameZh,
                    X = poi.x,
                    Y = poi.y,
                    Kind = poi.bodyType.ToString(),
                    Difficulty = poi.danger,
                    IsPoi = true
                });
            }

            foreach (var e in SectorMapCatalog.Edges)
            {
                if (e == null) continue;
                result.SectorEdges.Add(new PlotEdge
                {
                    FromId = e.a,
                    ToId = e.b,
                    Tag = e.route.ToString(),
                    Risky = e.rift
                });
            }

            foreach (var e in SectorMapCatalog.PoiEdges)
            {
                if (e == null) continue;
                result.SectorEdges.Add(new PlotEdge
                {
                    FromId = e.a,
                    ToId = e.b,
                    Tag = "Poi",
                    Risky = e.rift
                });
            }
        }

        private static string BuildMarkdown(Result result, GeneratedUniverse universe, MapDesignValidator.Report design)
        {
            var sb = new StringBuilder();
            var inv = CultureInfo.InvariantCulture;
            sb.AppendLine("# Map overview");
            sb.AppendLine();
            sb.AppendLine("- Seed: `" + result.Seed + "`");
            sb.AppendLine("- Universe valid: **" + (universe.validation?.isValid == true) + "**");
            sb.AppendLine("- Design valid: **" + design.Ok + "**");
            sb.AppendLine("- Combined: **" + (result.ValidationOk ? "PASS" : "FAIL") + "**");
            sb.AppendLine();

            sb.AppendLine("## Universe kind mix");
            sb.AppendLine();
            sb.AppendLine("| Kind | Count |");
            sb.AppendLine("| --- | ---: |");
            var counts = new Dictionary<string, int>();
            foreach (var s in universe.sectors)
            {
                if (s == null) continue;
                var key = s.kind.ToString();
                counts.TryGetValue(key, out var n);
                counts[key] = n + 1;
            }

            foreach (var kv in counts)
                sb.Append("| ").Append(kv.Key).Append(" | ").Append(kv.Value.ToString(inv)).AppendLine(" |");

            sb.AppendLine();
            sb.AppendLine("## Universe sectors");
            sb.AppendLine();
            sb.AppendLine("| Id | Name | Ring | Kind | Diff | x | y |");
            sb.AppendLine("| --- | --- | --- | --- | ---: | ---: | ---: |");
            foreach (var s in universe.sectors)
            {
                if (s == null) continue;
                sb.Append("| `").Append(s.sectorId).Append("` | ")
                    .Append(s.displayNameZh).Append(" | ")
                    .Append(s.ring).Append(" | ")
                    .Append(s.kind).Append(" | ")
                    .Append(s.difficulty.ToString(inv)).Append(" | ")
                    .Append(s.x.ToString("0.0", inv)).Append(" | ")
                    .Append(s.y.ToString("0.0", inv)).AppendLine(" |");
            }

            sb.AppendLine();
            sb.AppendLine("## Frontier VII bodies + POIs");
            sb.AppendLine();
            sb.AppendLine("| Id | Name | Type | Region / Anchor | Danger |");
            sb.AppendLine("| --- | --- | --- | --- | ---: |");
            foreach (var body in SectorMapCatalog.Bodies)
            {
                if (body == null) continue;
                var region = body.regionIds != null && body.regionIds.Length > 0 ? body.regionIds[0] : "";
                sb.Append("| `").Append(body.bodyId).Append("` | ")
                    .Append(body.displayNameZh).Append(" | ")
                    .Append(body.bodyType).Append(" | `")
                    .Append(region).Append("` | ")
                    .Append(body.danger.ToString(inv)).AppendLine(" |");
            }

            foreach (var poi in SectorMapCatalog.PointsOfInterest)
            {
                if (poi == null) continue;
                var anchor = SectorMapCatalog.FindPoiAnchorBodyId(poi.bodyId);
                sb.Append("| `").Append(poi.bodyId).Append("` | ")
                    .Append(poi.displayNameZh).Append(" | ")
                    .Append(poi.bodyType).Append(" | `")
                    .Append(anchor).Append("` | ")
                    .Append(poi.danger.ToString(inv)).AppendLine(" |");
            }

            sb.AppendLine();
            sb.AppendLine("## Campaign stages");
            sb.AppendLine();
            sb.AppendLine("| Region | Stages | Elite | Boss | Opener power | Boss power |");
            sb.AppendLine("| --- | ---: | ---: | ---: | ---: | ---: |");
            foreach (var region in RegionCatalog.All)
            {
                if (region == null) continue;
                var campaign = NodeCampaignCatalog.Get(region.regionId);
                int elite = 0, boss = 0, opener = 0, bossPower = 0;
                if (campaign?.stages != null)
                {
                    if (campaign.stages.Length > 0 && campaign.stages[0] != null)
                        opener = campaign.stages[0].recommendedPower;
                    foreach (var stage in campaign.stages)
                    {
                        if (stage == null) continue;
                        if (stage.stageType == BattleStageType.Elite) elite++;
                        if (stage.stageType == BattleStageType.Boss)
                        {
                            boss++;
                            bossPower = stage.recommendedPower;
                        }
                    }
                }

                sb.Append("| `").Append(region.regionId).Append("` | ")
                    .Append((campaign?.StageCount ?? 0).ToString(inv)).Append(" | ")
                    .Append(elite.ToString(inv)).Append(" | ")
                    .Append(boss.ToString(inv)).Append(" | ")
                    .Append(opener.ToString(inv)).Append(" | ")
                    .Append(bossPower.ToString(inv)).AppendLine(" |");
            }

            sb.AppendLine();
            sb.AppendLine("## Design validation");
            sb.AppendLine();
            sb.Append(design.ToMarkdown());

            if (universe.validation?.issues != null && universe.validation.issues.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("## Universe validation issues");
                sb.AppendLine();
                foreach (var issue in universe.validation.issues)
                {
                    sb.Append("- `").Append(issue.code).Append("`: ").Append(issue.message).AppendLine();
                }
            }

            return sb.ToString();
        }
    }
}
