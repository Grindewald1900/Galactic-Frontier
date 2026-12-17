using System.Collections.Generic;
using System.Text;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.World.Domain;

namespace Assets.Resources.Scripts.Quest.Domain
{
    /// <summary>
    /// Static integrity checks for <see cref="QuestCatalog"/>:
    /// unique ids, dependency DAG, reward/region/body/gather/enemy refs, story reachability.
    /// </summary>
    public static class QuestCatalogValidator
    {
        public sealed class Issue
        {
            public string Code;
            public string Message;
            public string QuestId;
        }

        public sealed class Report
        {
            public readonly List<Issue> Issues = new List<Issue>();
            public bool Ok => Issues.Count == 0;

            public string ToMarkdown()
            {
                var sb = new StringBuilder();
                sb.AppendLine("# QuestCatalog validation");
                sb.AppendLine();
                sb.AppendLine(Ok ? "**PASS** — no issues." : $"**FAIL** — {Issues.Count} issue(s).");
                sb.AppendLine();
                foreach (var issue in Issues)
                {
                    sb.Append("- `").Append(issue.Code).Append("`");
                    if (!string.IsNullOrEmpty(issue.QuestId))
                        sb.Append(" @ `").Append(issue.QuestId).Append("`");
                    sb.Append(": ").Append(issue.Message).AppendLine();
                }

                return sb.ToString();
            }
        }

        public static Report Validate()
        {
            var report = new Report();
            var all = QuestCatalog.All;
            if (all == null || all.Count == 0)
            {
                report.Issues.Add(new Issue { Code = "empty", Message = "QuestCatalog is empty." });
                return report;
            }

            var byId = new Dictionary<string, QuestDef>();
            foreach (var def in all)
            {
                if (def == null || string.IsNullOrEmpty(def.questId))
                {
                    report.Issues.Add(new Issue { Code = "null_def", Message = "Null or empty questId in catalog." });
                    continue;
                }

                if (byId.ContainsKey(def.questId))
                {
                    report.Issues.Add(new Issue
                    {
                        Code = "duplicate_id",
                        QuestId = def.questId,
                        Message = "Duplicate questId."
                    });
                    continue;
                }

                byId[def.questId] = def;
            }

            foreach (var kv in byId)
            {
                var def = kv.Value;
                ValidateDepends(def, byId, report);
                ValidateRewards(def, report);
                ValidateWorldRefs(def, report);
                ValidateLinkedOb(def, byId, report);
            }

            DetectCycles(byId, report);
            ValidateStoryReachability(byId, report);
            return report;
        }

        private static void ValidateDepends(QuestDef def, Dictionary<string, QuestDef> byId, Report report)
        {
            if (def.dependsOn == null) return;
            foreach (var dep in def.dependsOn)
            {
                if (string.IsNullOrEmpty(dep)) continue;
                if (!byId.ContainsKey(dep))
                {
                    report.Issues.Add(new Issue
                    {
                        Code = "missing_dep",
                        QuestId = def.questId,
                        Message = "dependsOn references unknown quest '" + dep + "'."
                    });
                }
            }
        }

        private static void ValidateRewards(QuestDef def, Report report)
        {
            if (def.rewards == null) return;
            foreach (var reward in def.rewards)
            {
                if (reward == null) continue;
                if (string.Equals(reward.kind, "credits", System.StringComparison.OrdinalIgnoreCase))
                    continue;
                if (string.IsNullOrEmpty(reward.itemDefId))
                {
                    report.Issues.Add(new Issue
                    {
                        Code = "reward_empty_item",
                        QuestId = def.questId,
                        Message = "Item reward has empty itemDefId."
                    });
                    continue;
                }

                if (ItemCatalog.Get(reward.itemDefId) == null)
                {
                    report.Issues.Add(new Issue
                    {
                        Code = "reward_unknown_item",
                        QuestId = def.questId,
                        Message = "Reward item '" + reward.itemDefId + "' not in ItemCatalog."
                    });
                }
            }
        }

        private static void ValidateWorldRefs(QuestDef def, Report report)
        {
            if (!string.IsNullOrEmpty(def.regionId) && RegionCatalog.Get(def.regionId) == null)
            {
                report.Issues.Add(new Issue
                {
                    Code = "unknown_region",
                    QuestId = def.questId,
                    Message = "regionId '" + def.regionId + "' not in RegionCatalog."
                });
            }

            if (!string.IsNullOrEmpty(def.bodyId) && SectorMapCatalog.Get(def.bodyId) == null)
            {
                report.Issues.Add(new Issue
                {
                    Code = "unknown_body",
                    QuestId = def.questId,
                    Message = "bodyId '" + def.bodyId + "' not in SectorMapCatalog."
                });
            }

            if (!string.IsNullOrEmpty(def.gatherNodeId) && GatherNodeCatalog.Get(def.gatherNodeId) == null)
            {
                report.Issues.Add(new Issue
                {
                    Code = "unknown_gather",
                    QuestId = def.questId,
                    Message = "gatherNodeId '" + def.gatherNodeId + "' not in GatherNodeCatalog."
                });
            }

            if (!string.IsNullOrEmpty(def.regionId))
            {
                var region = RegionCatalog.Get(def.regionId);
                if (region != null)
                {
                    ValidateEncounter(def, region.mainEncounterId, "mainEncounterId", report);
                    ValidateEncounter(def, region.farmEncounterId, "farmEncounterId", report);
                }
            }
        }

        private static void ValidateEncounter(QuestDef def, string encounterId, string field, Report report)
        {
            if (string.IsNullOrEmpty(encounterId)) return;
            if (EncounterCatalog.Get(encounterId) == null)
            {
                report.Issues.Add(new Issue
                {
                    Code = "unknown_encounter",
                    QuestId = def.questId,
                    Message = field + " '" + encounterId + "' not in EncounterCatalog."
                });
            }
        }

        private static void ValidateLinkedOb(QuestDef def, Dictionary<string, QuestDef> byId, Report report)
        {
            if (string.IsNullOrEmpty(def.linkedOnboardingStepId)) return;
            if (!byId.TryGetValue(def.linkedOnboardingStepId, out var ob) || ob.type != QuestType.Onboarding)
            {
                report.Issues.Add(new Issue
                {
                    Code = "bad_linked_ob",
                    QuestId = def.questId,
                    Message = "linkedOnboardingStepId '" + def.linkedOnboardingStepId + "' is not an Onboarding quest."
                });
            }
        }

        private static void DetectCycles(Dictionary<string, QuestDef> byId, Report report)
        {
            var state = new Dictionary<string, int>(); // 0=unseen 1=stack 2=done
            foreach (var id in byId.Keys)
                state[id] = 0;

            foreach (var id in byId.Keys)
            {
                if (state[id] != 0) continue;
                if (DfsCycle(id, byId, state, report))
                    return;
            }
        }

        private static bool DfsCycle(
            string id, Dictionary<string, QuestDef> byId, Dictionary<string, int> state, Report report)
        {
            state[id] = 1;
            var def = byId[id];
            if (def.dependsOn != null)
            {
                foreach (var dep in def.dependsOn)
                {
                    if (string.IsNullOrEmpty(dep) || !byId.ContainsKey(dep)) continue;
                    if (state[dep] == 1)
                    {
                        report.Issues.Add(new Issue
                        {
                            Code = "cycle",
                            QuestId = id,
                            Message = "Dependency cycle involving '" + dep + "'."
                        });
                        return true;
                    }

                    if (state[dep] == 0 && DfsCycle(dep, byId, state, report))
                        return true;
                }
            }

            state[id] = 2;
            return false;
        }

        /// <summary>
        /// Every Story quest must be reachable from a Story root (no dependsOn, or deps only outside Story).
        /// </summary>
        private static void ValidateStoryReachability(Dictionary<string, QuestDef> byId, Report report)
        {
            var storyIds = new List<string>();
            foreach (var kv in byId)
            {
                if (kv.Value.type == QuestType.Story)
                    storyIds.Add(kv.Key);
            }

            var reachable = new HashSet<string>();
            var queue = new Queue<string>();
            foreach (var id in storyIds)
            {
                var def = byId[id];
                bool root = true;
                if (def.dependsOn != null)
                {
                    foreach (var dep in def.dependsOn)
                    {
                        if (string.IsNullOrEmpty(dep) || !byId.ContainsKey(dep)) continue;
                        if (byId[dep].type == QuestType.Story)
                        {
                            root = false;
                            break;
                        }
                    }
                }

                if (root)
                {
                    reachable.Add(id);
                    queue.Enqueue(id);
                }
            }

            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                foreach (var id in storyIds)
                {
                    if (reachable.Contains(id)) continue;
                    var def = byId[id];
                    if (def.dependsOn == null) continue;
                    bool allStoryDepsMet = true;
                    bool mentionsCur = false;
                    foreach (var dep in def.dependsOn)
                    {
                        if (string.IsNullOrEmpty(dep) || !byId.ContainsKey(dep)) continue;
                        if (byId[dep].type != QuestType.Story) continue;
                        if (dep == cur) mentionsCur = true;
                        if (!reachable.Contains(dep))
                            allStoryDepsMet = false;
                    }

                    if (mentionsCur && allStoryDepsMet)
                    {
                        reachable.Add(id);
                        queue.Enqueue(id);
                    }
                }
            }

            foreach (var id in storyIds)
            {
                if (reachable.Contains(id)) continue;
                report.Issues.Add(new Issue
                {
                    Code = "unreachable_story",
                    QuestId = id,
                    Message = "Story quest is not reachable from chapter roots (broken reward path)."
                });
            }
        }
    }
}
