using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Assets.Resources.Scripts.Quest.Domain.Cond;

namespace Assets.Resources.Scripts.Quest.Domain
{
    public sealed class QuestCatalogV2Issue
    {
        public string QuestId;
        public string Message;
        public bool Error = true;

        public QuestCatalogV2Issue(string questId, string message, bool error = true)
        {
            QuestId = questId ?? "";
            Message = message ?? "";
            Error = error;
        }

        public override string ToString() => (string.IsNullOrEmpty(QuestId) ? "" : QuestId + ": ") + Message;
    }

    public sealed class QuestCatalogV2Report
    {
        public readonly List<QuestCatalogV2Issue> Issues = new List<QuestCatalogV2Issue>();
        public int QuestCount;
        public readonly HashSet<string> OnMainSpine = new HashSet<string>(StringComparer.Ordinal);
        public int ErrorCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Issues.Count; i++) if (Issues[i].Error) n++;
                return n;
            }
        }
        public bool Ok => ErrorCount == 0;

        public string ToMarkdown()
        {
            if (Ok) return "OK (" + QuestCount + " quests)";
            var sb = new System.Text.StringBuilder();
            foreach (var issue in Issues)
                if (issue.Error) sb.Append("- ").Append(issue).Append('\n');
            return sb.ToString();
        }
    }

    public sealed class QuestCatalogIdSet
    {
        public HashSet<string> Regions;
        public HashSet<string> Bodies;
        public HashSet<string> Pois;
        public HashSet<string> Lanes;
        public HashSet<string> Items;
        public HashSet<string> Recipes;
        public HashSet<string> Lines;
        public HashSet<string> Modules;
        public HashSet<string> Encounters;
        public HashSet<string> Characters;
        public HashSet<string> Dialogues;
        public HashSet<string> Quests;
        public HashSet<string> Features;
        public HashSet<string> LegacyIds;

        public static HashSet<string> RequiredFeatureUnlockIds { get; } = new HashSet<string>(StringComparer.Ordinal)
        {
            "ob_formation", "ob_first_battle", "ch1_prologue", "ob_gather", "ob_craft"
        };

        public static HashSet<string> RequiredDeckUnlockIds { get; } = new HashSet<string>(StringComparer.Ordinal)
        {
            "ch1_open_the_lock", "ch4_line_online", "ch6_second_signal"
        };
    }

    public static class QuestCatalogValidatorV2
    {
        private static readonly Regex IdPattern = new Regex("^[a-z][0-9]{2}_[a-z0-9_]+$", RegexOptions.Compiled);
        private static readonly HashSet<string> Categories = new HashSet<string>(StringComparer.Ordinal)
        { "Main", "Production", "Gathering", "Exploration", "Npc" };
        private static readonly HashSet<string> Statuses = new HashSet<string>(StringComparer.Ordinal)
        { "P1-Ready", "P1-Adapted", "P2-Reserved" };
        private static readonly HashSet<string> ResetPolicies = new HashSet<string>(StringComparer.Ordinal)
        { "never", "onClaim" };

        public static QuestCatalogV2Report Validate(QuestCatalogFileV2 file, QuestCatalogIdSet ids = null)
        {
            var report = new QuestCatalogV2Report();
            if (file == null || file.quests == null)
            {
                report.Issues.Add(new QuestCatalogV2Issue("", "Catalog is empty"));
                return report;
            }
            report.QuestCount = file.quests.Count;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var byId = new Dictionary<string, QuestDefV2>(StringComparer.Ordinal);
            var edges = new List<KeyValuePair<string, string>>();

            foreach (var quest in file.quests)
            {
                if (quest == null)
                {
                    report.Issues.Add(new QuestCatalogV2Issue("", "Null quest entry"));
                    continue;
                }
                string id = quest.id ?? "";
                if (string.IsNullOrEmpty(id) || !IdPattern.IsMatch(id))
                    report.Issues.Add(new QuestCatalogV2Issue(id, "Invalid id"));
                if (!seen.Add(id))
                    report.Issues.Add(new QuestCatalogV2Issue(id, "Duplicate id"));
                else
                    byId[id] = quest;

                if (!Categories.Contains(quest.category ?? ""))
                    report.Issues.Add(new QuestCatalogV2Issue(id, "Invalid category " + quest.category));
                if (!Statuses.Contains(quest.p1Status ?? ""))
                    report.Issues.Add(new QuestCatalogV2Issue(id, "Invalid p1Status " + quest.p1Status));
                if (!string.IsNullOrEmpty(quest.resetPolicy) && !ResetPolicies.Contains(quest.resetPolicy))
                    report.Issues.Add(new QuestCatalogV2Issue(id, "Invalid resetPolicy " + quest.resetPolicy));
                if (quest.priority < 0)
                    report.Issues.Add(new QuestCatalogV2Issue(id, "priority must be >= 0"));
                if (quest.P1Status == QuestP1Status.Reserved && string.IsNullOrEmpty(quest.featureGate))
                    report.Issues.Add(new QuestCatalogV2Issue(id, "P2-Reserved quest needs a non-empty featureGate"));

                var allowP2 = quest.P1Status == QuestP1Status.Reserved;
                ValidateExpr(report, id, "trigger", quest.trigger, allowP2, ids);
                ValidateExpr(report, id, "goal", quest.goal, allowP2, ids);

                foreach (var claimed in ClaimedIds(quest))
                    edges.Add(new KeyValuePair<string, string>(id, claimed));

                if (string.Equals(quest.action != null ? quest.action.type : "", "launchEncounter", StringComparison.Ordinal))
                {
                    string encounterId = quest.action.encounterId ?? "";
                    string regionId = quest.action.regionId ?? "";
                    // D9 isolates R7 with BattleController.LaunchEncounter(..., suppressRegionProgression: true).
                    // Rule 5 therefore requires a valid encounter/region and a parseable trigger/goal,
                    // not region.beacon(action.regionId) in the trigger (M-13–M-16 are story-gated).
                    if (string.IsNullOrEmpty(encounterId))
                        report.Issues.Add(new QuestCatalogV2Issue(id, "launchEncounter requires a non-empty encounterId"));
                    else if (HasSet(ids?.Encounters) && !ids.Encounters.Contains(encounterId))
                        report.Issues.Add(new QuestCatalogV2Issue(id, "Unknown encounter " + encounterId));
                    if (string.IsNullOrEmpty(regionId))
                        report.Issues.Add(new QuestCatalogV2Issue(id, "launchEncounter requires a non-empty regionId"));
                    if (string.IsNullOrWhiteSpace(quest.trigger))
                        report.Issues.Add(new QuestCatalogV2Issue(id, "launchEncounter requires a non-empty trigger"));
                    if (string.IsNullOrWhiteSpace(quest.goal))
                        report.Issues.Add(new QuestCatalogV2Issue(id, "launchEncounter requires a non-empty goal"));
                }
            }

            foreach (var edge in edges)
            {
                if (!byId.ContainsKey(edge.Value))
                    report.Issues.Add(new QuestCatalogV2Issue(edge.Key, "quest.claimed references unknown quest " + edge.Value));
                else if (byId[edge.Value].P1Status == QuestP1Status.Reserved)
                    report.Issues.Add(new QuestCatalogV2Issue(edge.Key, "quest.claimed cannot depend on Reserved quest " + edge.Value));
            }
            DetectCycles(report, seen, edges);

            foreach (var id in BuildOnMainSpine(file))
                report.OnMainSpine.Add(id);

            ValidateLegacyCoverage(report, file, ids);
            return report;
        }

        public static bool IsOnMainSpine(string id, QuestCatalogFileV2 file)
        {
            return !string.IsNullOrEmpty(id) && BuildOnMainSpine(file).Contains(id);
        }

        public static HashSet<string> BuildOnMainSpine(QuestCatalogFileV2 file)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (file?.quests == null) return set;
            var deps = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var quest in file.quests)
            {
                if (quest == null || string.IsNullOrEmpty(quest.id)) continue;
                deps[quest.id] = new List<string>(ClaimedIds(quest));
            }
            var stack = new Stack<string>();
            foreach (var quest in file.quests)
            {
                if (quest == null || quest.category != "Main") continue;
                foreach (var claimed in deps[quest.id]) stack.Push(claimed);
            }
            // Transitive ancestors of Main (the forced prereq chain, §3.0), not only
            // ids directly named in a Main trigger. Direct-only would miss G-02 / P-06 /
            // P-09 / P-10, which the queue-bypass list is required to include.
            while (stack.Count > 0)
            {
                string id = stack.Pop();
                if (string.IsNullOrEmpty(id) || !set.Add(id)) continue;
                List<string> next;
                if (deps.TryGetValue(id, out next))
                    foreach (var claimed in next) stack.Push(claimed);
            }
            return set;
        }

        public static bool IsGoalVolatile(QuestDefV2 def)
        {
            if (def == null) return false;
            try { return CondValidator.ReferencesItemCountOrCredits(CondParser.Parse(def.goal ?? "")); }
            catch { return (def.goal ?? "").IndexOf("item.count", StringComparison.Ordinal) >= 0 || (def.goal ?? "").IndexOf("credits", StringComparison.Ordinal) >= 0; }
        }

        public static bool IsP1Pooled(QuestDefV2 def) =>
            def != null && def.P1Status != QuestP1Status.Reserved;

        public static HashSet<string> CollectLegacyQuestIds()
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            foreach (var field in typeof(QuestIds).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.IsLiteral && !field.IsInitOnly && field.FieldType == typeof(string))
                {
                    var value = field.GetRawConstantValue() as string;
                    // QuestIds also holds body_* map constants; those are not v1 quest IDs.
                    if (!string.IsNullOrEmpty(value) && !value.StartsWith("body_", StringComparison.Ordinal))
                        set.Add(value);
                }
            }
            return set;
        }

        private static void ValidateExpr(QuestCatalogV2Report report, string id, string field, string expr, bool allowP2, QuestCatalogIdSet ids)
        {
            CondNode ast;
            try { ast = CondParser.Parse(expr ?? ""); }
            catch (Exception ex)
            {
                report.Issues.Add(new QuestCatalogV2Issue(id, field + " parse: " + ex.Message));
                return;
            }
            foreach (var issue in CondValidator.Validate(ast, new CondValidationOptions { AllowP2 = allowP2 }))
                report.Issues.Add(new QuestCatalogV2Issue(id, field + ": " + issue.Message));
            if (ids == null) return;
            foreach (var reference in CondValidator.CollectIds(ast))
            {
                if (reference.Id == "*" || string.IsNullOrEmpty(reference.Id)) continue;
                var set = SetFor(ids, reference.Kind);
                if (!HasSet(set)) continue;
                if (!set.Contains(reference.Id))
                    report.Issues.Add(new QuestCatalogV2Issue(id, field + " unknown " + reference.Kind + " id " + reference.Id));
            }
        }

        private static HashSet<string> SetFor(QuestCatalogIdSet ids, string kind)
        {
            switch (kind)
            {
                case "region": return ids.Regions;
                case "body": return Union(ids.Bodies, ids.Pois);
                case "poi": return ids.Pois;
                case "lane": return ids.Lanes;
                case "item": return ids.Items;
                case "recipe": return ids.Recipes;
                case "line": return ids.Lines;
                case "module": return ids.Modules;
                case "encounter": return ids.Encounters;
                case "character": return ids.Characters;
                case "dialogue": return ids.Dialogues;
                case "quest": return ids.Quests;
                case "feature": return ids.Features;
                case "legacy": return ids.LegacyIds;
                default: return null;
            }
        }

        private static HashSet<string> Union(HashSet<string> a, HashSet<string> b)
        {
            if (!HasSet(a) && !HasSet(b)) return null;
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (HasSet(a)) set.UnionWith(a);
            if (HasSet(b)) set.UnionWith(b);
            return set;
        }

        private static bool HasSet(HashSet<string> set) => set != null && set.Count > 0;

        private static IEnumerable<string> ClaimedIds(QuestDefV2 quest)
        {
            var ids = new List<string>();
            foreach (var field in new[] { quest.trigger, quest.goal })
            {
                try { ids.AddRange(CondValidator.CollectQuestClaimedIds(CondParser.Parse(field ?? ""))); }
                catch { /* parse errors reported elsewhere */ }
            }
            return ids;
        }

        private static void DetectCycles(QuestCatalogV2Report report, HashSet<string> nodes, List<KeyValuePair<string, string>> edges)
        {
            var outgoing = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var id in nodes) outgoing[id] = new List<string>();
            foreach (var edge in edges)
            {
                if (edge.Key == edge.Value)
                    report.Issues.Add(new QuestCatalogV2Issue(edge.Key, "quest.claimed cycle (self)"));
                if (outgoing.ContainsKey(edge.Key) && outgoing.ContainsKey(edge.Value))
                    outgoing[edge.Key].Add(edge.Value);
            }
            var state = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var id in nodes) state[id] = 0;
            foreach (var id in nodes)
                Dfs(id, outgoing, state, report, new List<string>());
        }

        private static void Dfs(string id, Dictionary<string, List<string>> outgoing, Dictionary<string, int> state, QuestCatalogV2Report report, List<string> stack)
        {
            if (state[id] == 1)
            {
                report.Issues.Add(new QuestCatalogV2Issue(id, "quest.claimed cycle involving " + string.Join(" -> ", stack) + " -> " + id));
                return;
            }
            if (state[id] == 2) return;
            state[id] = 1;
            stack.Add(id);
            foreach (var next in outgoing[id]) Dfs(next, outgoing, state, report, stack);
            stack.RemoveAt(stack.Count - 1);
            state[id] = 2;
        }

        private static void ValidateLegacyCoverage(QuestCatalogV2Report report, QuestCatalogFileV2 file, QuestCatalogIdSet ids)
        {
            var knownLegacy = HasSet(ids?.LegacyIds) ? ids.LegacyIds : CollectLegacyQuestIds();
            var covered = new HashSet<string>(StringComparer.Ordinal);
            foreach (var quest in file.quests)
            {
                if (quest?.legacyIds == null) continue;
                foreach (var legacy in quest.legacyIds)
                {
                    if (string.IsNullOrEmpty(legacy)) continue;
                    if (knownLegacy.Count > 0 && !knownLegacy.Contains(legacy))
                        report.Issues.Add(new QuestCatalogV2Issue(quest.id, "legacyId not in v1 QuestIds: " + legacy));
                    covered.Add(legacy);
                }
                if (quest.unlockEffects == null) continue;
                foreach (var effect in quest.unlockEffects)
                {
                    if (effect != null && (effect.type == "legacyClaim" || effect.type == "legacyGate") && !string.IsNullOrEmpty(effect.id))
                        covered.Add(effect.id);
                }
            }
            foreach (var id in knownLegacy)
                if (!covered.Contains(id))
                    report.Issues.Add(new QuestCatalogV2Issue("", "Legacy id not covered: " + id));
            foreach (var id in QuestCatalogIdSet.RequiredFeatureUnlockIds)
                if (!covered.Contains(id))
                    report.Issues.Add(new QuestCatalogV2Issue("", "FeatureUnlock requiredStepId not covered: " + id));
            foreach (var id in QuestCatalogIdSet.RequiredDeckUnlockIds)
                if (!covered.Contains(id))
                    report.Issues.Add(new QuestCatalogV2Issue("", "DeckUnlock legacy id not covered: " + id));
        }
    }
}
