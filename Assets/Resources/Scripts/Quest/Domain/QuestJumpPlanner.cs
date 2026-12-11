using System;
using System.Collections.Generic;
using System.Reflection;
using Assets.Resources.Scripts.Quest.Domain.Cond;

namespace Assets.Resources.Scripts.Quest.Domain
{
    /// <summary>State a debug jump writes so a v2 quest lands on the board as if its chain had been played.</summary>
    public sealed class QuestJumpPlan
    {
        public string TargetId = "";
        public int Chapter;
        /// <summary>Predecessors to mark claimed, dependencies first.</summary>
        public readonly List<string> ClaimIds = new List<string>();
        public readonly List<string> LegacyClaimIds = new List<string>();
        public readonly List<string> LegacyGateIds = new List<string>();
        public readonly List<string> FlagNames = new List<string>();
        /// <summary>Target trigger terms the plan cannot write (world state); the target is opened anyway.</summary>
        public readonly List<string> UnresolvedTriggerTerms = new List<string>();
    }

    /// <summary>Pure planner behind <c>gf jump_quest</c> for v2 ids (Quests.json).</summary>
    public static class QuestJumpPlanner
    {
        /// <summary>Resolve by v2 id or displayId (e.g. M-13), case-insensitive on displayId.</summary>
        public static QuestDefV2 Resolve(QuestCatalogFileV2 catalog, string raw)
        {
            if (catalog?.quests == null || string.IsNullOrWhiteSpace(raw)) return null;
            raw = raw.Trim();
            var byId = QuestBoardRules.FindDef(catalog, raw);
            if (byId != null) return byId;
            foreach (var def in catalog.quests)
            {
                if (def != null && string.Equals(def.displayId, raw, StringComparison.OrdinalIgnoreCase))
                    return def;
            }

            return null;
        }

        /// <summary>v2 quest that carries a v1 id in its <c>legacyIds</c>; prefers the one whose first legacy id matches.</summary>
        public static QuestDefV2 FindByLegacyId(QuestCatalogFileV2 catalog, string legacyId)
        {
            if (catalog?.quests == null || string.IsNullOrEmpty(legacyId)) return null;
            QuestDefV2 any = null;
            foreach (var def in catalog.quests)
            {
                if (def?.legacyIds == null) continue;
                int index = def.legacyIds.IndexOf(legacyId);
                if (index == 0) return def;
                if (index > 0 && any == null) any = def;
            }

            return any;
        }

        /// <param name="featureRequiredStep">Maps a feature id to the legacy step that unlocks it (FeatureUnlockCatalog).</param>
        public static QuestJumpPlan Plan(QuestCatalogFileV2 catalog, string targetId, Func<string, string> featureRequiredStep = null)
        {
            var target = QuestBoardRules.FindDef(catalog, targetId);
            if (target == null) return null;
            var plan = new QuestJumpPlan { TargetId = target.id, Chapter = target.chapter };
            var visiting = new HashSet<string>(StringComparer.Ordinal) { target.id };
            var done = new HashSet<string>(StringComparer.Ordinal);

            foreach (var id in ClaimedRefs(target.trigger))
                Visit(id);

            CollectTriggerNeeds(target.trigger, plan, featureRequiredStep, reportUnresolved: true);
            return plan;

            void Visit(string id)
            {
                if (string.IsNullOrEmpty(id) || done.Contains(id) || !visiting.Add(id)) return;
                var def = QuestBoardRules.FindDef(catalog, id);
                if (def != null)
                {
                    foreach (var dep in ClaimedRefs(def.trigger))
                        Visit(dep);
                    CollectTriggerNeeds(def.trigger, plan, featureRequiredStep, reportUnresolved: false);
                    foreach (var flag in FlagRefs(def.goal))
                        AddUnique(plan.FlagNames, flag);
                    if (def.unlockEffects != null)
                    {
                        foreach (var effect in def.unlockEffects)
                        {
                            if (effect == null || string.IsNullOrEmpty(effect.id)) continue;
                            if (effect.type == "legacyClaim") AddUnique(plan.LegacyClaimIds, effect.id);
                            else if (effect.type == "legacyGate") AddUnique(plan.LegacyGateIds, effect.id);
                        }
                    }

                    if (def.chapter > plan.Chapter) plan.Chapter = def.chapter;
                    plan.ClaimIds.Add(id);
                }

                visiting.Remove(id);
                done.Add(id);
            }
        }

        /// <summary>Writes the plan into a v2 state and opens the target (Available, or Active when autoAccept).</summary>
        public static void Apply(QuestCatalogFileV2 catalog, QuestStateV2 state, QuestJumpPlan plan)
        {
            if (state == null || plan == null) return;
            state.records ??= new List<QuestRecord>();
            state.legacyClaimedIds ??= new List<string>();
            state.legacyGateIds ??= new List<string>();
            state.unseenIds ??= new List<string>();
            state.flags ??= new QuestFlags();

            foreach (var id in plan.ClaimIds)
                MarkClaimed(catalog, state, id);
            foreach (var id in plan.LegacyClaimIds) AddUnique(state.legacyClaimedIds, id);
            foreach (var id in plan.LegacyGateIds) AddUnique(state.legacyGateIds, id);
            ApplyFlags(state.flags, plan);
            OpenTarget(catalog, state, plan.TargetId);
        }

        /// <summary>Sets every planned flag on <paramref name="flags"/> (the v1 mirror must match or a sync clobbers v2).</summary>
        public static void ApplyFlags(QuestFlags flags, QuestJumpPlan plan)
        {
            if (flags == null || plan == null) return;
            foreach (var name in plan.FlagNames)
            {
                var field = typeof(QuestFlags).GetField(name, BindingFlags.Public | BindingFlags.Instance);
                if (field != null && field.FieldType == typeof(bool))
                    field.SetValue(flags, true);
            }
        }

        /// <summary>
        /// Mirrors v1 claims into a v2 state: each v1 id becomes a legacy claim (its linked onboarding step a legacy
        /// gate), and v2 quests whose legacy ids are all covered become Claimed. Feature unlocks read v2 legacy ids.
        /// </summary>
        public static List<string> MirrorLegacyClaims(QuestCatalogFileV2 catalog, QuestStateV2 state, ICollection<string> v1ClaimedIds)
        {
            var mirrored = new List<string>();
            if (catalog?.quests == null || state == null || v1ClaimedIds == null) return mirrored;
            state.records ??= new List<QuestRecord>();
            state.legacyClaimedIds ??= new List<string>();
            state.legacyGateIds ??= new List<string>();
            var covered = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in v1ClaimedIds)
            {
                if (string.IsNullOrEmpty(id)) continue;
                AddUnique(state.legacyClaimedIds, id);
                covered.Add(id);
                var linked = LegacyQuestBridge.LinkedOnboarding(id, catalog);
                if (string.IsNullOrEmpty(linked) || v1ClaimedIds.Contains(linked)) continue;
                AddUnique(state.legacyGateIds, linked);
                covered.Add(linked);
            }

            foreach (var def in catalog.quests)
            {
                if (def?.legacyIds == null || def.legacyIds.Count == 0) continue;
                bool all = true;
                foreach (var legacy in def.legacyIds)
                {
                    if (!covered.Contains(legacy)) { all = false; break; }
                }

                if (!all) continue;
                var record = QuestBoardRules.FindRecord(state, def.id);
                if (record != null && (QuestLifecycle)record.status == QuestLifecycle.Claimed) continue;
                MarkClaimed(catalog, state, def.id);
                if (def.unlockEffects != null)
                {
                    foreach (var effect in def.unlockEffects)
                    {
                        if (effect == null || string.IsNullOrEmpty(effect.id)) continue;
                        if (effect.type == "legacyClaim") AddUnique(state.legacyClaimedIds, effect.id);
                        else if (effect.type == "legacyGate") AddUnique(state.legacyGateIds, effect.id);
                    }
                }

                mirrored.Add(def.id);
            }

            return mirrored;
        }

        public static IEnumerable<string> ClaimedRefs(string expr)
        {
            var list = new List<string>();
            Walk(SafeParse(expr), node =>
            {
                if (node.Kind == CondKind.Call && node.Text == "quest.claimed" && node.Args.Count == 1)
                    list.Add(node.Args[0].Text);
            });
            return list;
        }

        public static IEnumerable<string> FlagRefs(string expr)
        {
            var list = new List<string>();
            Walk(SafeParse(expr), node =>
            {
                if (node.Kind == CondKind.Identifier && node.Text.StartsWith("flag.", StringComparison.Ordinal))
                    list.Add(node.Text.Substring(5));
            });
            return list;
        }

        private static void CollectTriggerNeeds(string trigger, QuestJumpPlan plan, Func<string, string> featureRequiredStep, bool reportUnresolved)
        {
            Walk(SafeParse(trigger), node =>
            {
                if (node.Kind == CondKind.Identifier)
                {
                    if (node.Text.StartsWith("flag.", StringComparison.Ordinal))
                        AddUnique(plan.FlagNames, node.Text.Substring(5));
                    else if (reportUnresolved)
                        AddUnique(plan.UnresolvedTriggerTerms, node.Text);
                    return;
                }

                if (node.Kind != CondKind.Call || node.Text == "quest.claimed" || node.Text == "countTrue") return;
                string arg = node.Args.Count > 0 ? node.Args[0].Text : "";
                if (node.Text == "feature.unlocked")
                {
                    var step = featureRequiredStep?.Invoke(arg);
                    if (!string.IsNullOrEmpty(step))
                    {
                        AddUnique(plan.LegacyGateIds, step);
                        return;
                    }
                }

                if (reportUnresolved)
                    AddUnique(plan.UnresolvedTriggerTerms, node.Text + "('" + arg + "')");
            });
        }

        private static void MarkClaimed(QuestCatalogFileV2 catalog, QuestStateV2 state, string id)
        {
            var record = QuestBoardRules.EnsureRecord(state, id);
            if (record.claimCount < 1) record.claimCount = 1;
            record.status = (int)QuestLifecycle.Claimed;
            if (record.unlockSeq == 0) record.unlockSeq = ++state.nextSeq;
            var def = QuestBoardRules.FindDef(catalog, id);
            if (def?.unlockEffects == null) return;
            record.grantedLegacyIds ??= new List<string>();
            foreach (var effect in def.unlockEffects)
            {
                if (effect != null && !string.IsNullOrEmpty(effect.id))
                    AddUnique(record.grantedLegacyIds, effect.id);
            }
        }

        private static void OpenTarget(QuestCatalogFileV2 catalog, QuestStateV2 state, string id)
        {
            var def = QuestBoardRules.FindDef(catalog, id);
            if (def == null) return;
            var record = QuestBoardRules.EnsureRecord(state, id);
            if ((QuestLifecycle)record.status != QuestLifecycle.Hidden) return;
            record.status = (int)(def.autoAccept ? QuestLifecycle.Active : QuestLifecycle.Available);
            record.cooldownUntilUtc = 0;
            record.unlockSeq = ++state.nextSeq;
            AddUnique(state.unseenIds, id);
        }

        private static CondNode SafeParse(string expr)
        {
            try { return CondParser.Parse(expr ?? ""); }
            catch { return null; }
        }

        /// <summary>Visits nodes outside a negation; terms under <c>!</c> are not prerequisites.</summary>
        private static void Walk(CondNode node, Action<CondNode> visit)
        {
            if (node == null) return;
            if (node.Kind == CondKind.Unary && node.Text == "!") return;
            visit(node);
            Walk(node.Left, visit);
            Walk(node.Right, visit);
            if (node.Args == null) return;
            foreach (var arg in node.Args)
                Walk(arg, visit);
        }

        private static void AddUnique(List<string> list, string id)
        {
            if (!string.IsNullOrEmpty(id) && !list.Contains(id)) list.Add(id);
        }
    }
}
