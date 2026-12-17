using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Assets.Resources.Scripts.Quest.Domain.Cond;

namespace Assets.Resources.Scripts.Quest.Domain
{
    /// <summary>Deterministic, idempotent, IO-free quest_v1 → quest_v2 migration (§4.3–§4.6).</summary>
    public static class QuestSaveMigrator
    {
        public const string SchemaV1 = "quest_v1";
        public const string SchemaV2 = "quest_v2";

        public static QuestState Normalize(QuestState v1)
        {
            v1 ??= new QuestState();
            v1.schema = string.IsNullOrEmpty(v1.schema) ? SchemaV1 : v1.schema;
            v1.claimedIds = UniqueSorted(v1.claimedIds);
            v1.completedIds = UniqueSorted(v1.completedIds);
            v1.completedGuideIds = UniqueSorted(v1.completedGuideIds);
            v1.playedDialogueIds = UniqueSorted(v1.playedDialogueIds);
            v1.trackedIds = UniqueSorted(v1.trackedIds);
            v1.activeLoopIds = UniqueSorted(v1.activeLoopIds);
            v1.loops ??= new List<QuestLoopProgress>();
            v1.flags ??= new QuestFlags();
            v1.activeOnboardingId ??= "";
            v1.activeStoryId ??= "";
            v1.routeChoice ??= "";
            // Sort loops by questId for determinism.
            v1.loops.Sort((a, b) => string.CompareOrdinal(a?.questId ?? "", b?.questId ?? ""));
            return v1;
        }

        public static QuestStateV2 Migrate(QuestState v1, QuestCatalogFileV2 catalog)
        {
            v1 = Normalize(v1);
            var claimed = new HashSet<string>(v1.claimedIds, StringComparer.Ordinal);
            if (v1.chapterSkipped)
                foreach (var id in LegacyIds.AllStory) claimed.Add(id);
            if (v1.onboardingComplete)
                foreach (var id in LegacyIds.AllOnboarding) claimed.Add(id);

            var active = new HashSet<string>(StringComparer.Ordinal);
            if (!string.IsNullOrEmpty(v1.activeStoryId)) active.Add(v1.activeStoryId);
            if (!string.IsNullOrEmpty(v1.activeOnboardingId)) active.Add(v1.activeOnboardingId);
            if (v1.activeLoopIds != null)
                foreach (var id in v1.activeLoopIds)
                    if (!string.IsNullOrEmpty(id)) active.Add(id);

            var v2 = EmptyV2(catalog?.catalogVersion ?? "");
            v2.migratedFrom = SchemaV1;
            if (catalog?.quests != null)
            {
                foreach (var q in catalog.quests)
                {
                    if (q == null || q.P1Status == QuestP1Status.Reserved) continue;
                    var rec = new QuestRecord { id = q.id };
                    var src = q.legacyIds ?? new List<string>();
                    var got = new List<string>();
                    foreach (var id in src)
                        if (!string.IsNullOrEmpty(id) && claimed.Contains(id)) got.Add(id);

                    if (q.repeatable && src.Count == 1 && src[0] != null && src[0].StartsWith("lp_", StringComparison.Ordinal))
                    {
                        int c = LoopCount(v1, src[0]);
                        int target = LoopTarget(q);
                        string key = LoopCounterKey(q);
                        if (c > 0 && !string.IsNullOrEmpty(key))
                            rec.counters.Add(new QuestCounter { key = key, value = Math.Min(c, Math.Max(1, target)) });
                        rec.status = (int)((active.Contains(src[0]) || c > 0) ? QuestLifecycle.Active : QuestLifecycle.Hidden);
                    }
                    else if (src.Count > 0 && got.Count == src.Count)
                    {
                        rec.status = (int)QuestLifecycle.Claimed;
                        rec.claimCount = 1;
                        rec.grantedLegacyIds = new List<string>(got);
                    }
                    else if (got.Count > 0)
                    {
                        rec.status = (int)QuestLifecycle.Active;
                        rec.grantedLegacyIds = new List<string>(got);
                    }
                    else if (AnyActive(src, active))
                    {
                        rec.status = (int)QuestLifecycle.Active;
                    }
                    else rec.status = (int)QuestLifecycle.Hidden;

                    if (rec.status != (int)QuestLifecycle.Hidden)
                        rec.unlockSeq = ++v2.nextSeq;
                    v2.records.Add(rec);
                }
            }

            var knownClaimed = new List<string>();
            foreach (var id in claimed)
                if (LegacyIds.IsKnown(id)) knownClaimed.Add(id);
            knownClaimed.Sort(StringComparer.Ordinal);
            v2.legacyClaimedIds = knownClaimed;

            var gates = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in claimed)
            {
                var gate = LegacyIds.LinkedGate(id, catalog);
                if (!string.IsNullOrEmpty(gate)) gates.Add(gate);
            }
            var gateList = new List<string>(gates);
            gateList.Sort(StringComparer.Ordinal);
            v2.legacyGateIds = gateList;

            v2.flags = CloneFlags(v1.flags);
            v2.playedDialogueIds = new List<string>(v1.playedDialogueIds ?? new List<string>());
            v2.completedGuideIds = new List<string>(v1.completedGuideIds ?? new List<string>());
            v2.routeChoice = v1.routeChoice ?? "";
            v2.chapterSkipped = v1.chapterSkipped;
            v2.trackedIds = MapTracked(v1.trackedIds, catalog, v2);
            if (v2.trackedIds.Count == 0)
                v2.trackedIds = FirstActiveMain(v2, catalog);
            v2.unseenIds = new List<string>();
            v2.migrationHash = Sha1Hex(CanonicalJson(v1));
            return v2;
        }

        public static QuestStateV2 EmptyV2(string catalogVersion)
        {
            return new QuestStateV2
            {
                schema = SchemaV2,
                catalogVersion = catalogVersion ?? "",
                records = new List<QuestRecord>(),
                legacyClaimedIds = new List<string>(),
                legacyGateIds = new List<string>(),
                flags = new QuestFlags(),
                stats = new List<QuestCounter>(),
                playedDialogueIds = new List<string>(),
                completedGuideIds = new List<string>(),
                trackedIds = new List<string>(),
                unseenIds = new List<string>()
            };
        }

        public static QuestState CreateDefaultV1()
        {
            return Normalize(new QuestState
            {
                schema = SchemaV1,
                activeOnboardingId = QuestIds.ObFormation,
                activeStoryId = QuestIds.ChPrologue,
                flags = new QuestFlags()
            });
        }

        public static QuestState MigrateFromLegacy(OnboardingMirror ob, ChapterMirror ch)
        {
            if (ob == null && ch == null) return null;
            var state = CreateDefaultV1();
            if (ob != null)
            {
                state.onboardingComplete = ob.chainCompleted;
                state.activeOnboardingId = ob.activeStepId ?? "";
                MergeIds(state.claimedIds, ob.claimedStepIds);
                MergeIds(state.completedIds, ob.completedStepIds);
                MergeIds(state.completedGuideIds, ob.completedGuideIds);
                if (ob.flags != null)
                {
                    state.flags.formationReady = ob.flags.formationReady;
                    state.flags.firstBattleWon = ob.flags.firstBattleWon;
                    state.flags.gatherStartedOrLooted = ob.flags.gatherStartedOrLooted;
                    state.flags.craftedOnce = ob.flags.craftedOnce;
                    state.flags.shopTradedOnce = ob.flags.shopTradedOnce;
                }
            }
            if (ch != null)
            {
                state.chapterComplete = ch.chapterCompleted;
                state.chapterSkipped = ch.chapterSkipped;
                if (!string.IsNullOrEmpty(ch.activeStepId))
                    state.activeStoryId = ch.activeStepId;
                MergeIds(state.claimedIds, ch.claimedStepIds);
                MergeIds(state.completedIds, ch.completedStepIds);
                MergeIds(state.completedGuideIds, ch.completedGuideIds);
                if (ch.flags != null)
                {
                    state.flags.prologueWon = ch.flags.prologueWon;
                    state.flags.emergencyRecruitDone = ch.flags.emergencyRecruitDone;
                    state.flags.chapterFormationReady = ch.flags.formationReady;
                    state.flags.outerCleanupWon = ch.flags.outerCleanupWon;
                    state.flags.miningSignalScanned = ch.flags.miningSignalScanned;
                    state.flags.miningSpurWon = ch.flags.miningSpurWon;
                    state.flags.strategyCompareShown = ch.flags.strategyCompareShown;
                    state.flags.gatherCycleSettled = ch.flags.gatherCycleSettled;
                    state.flags.craftedOnce = state.flags.craftedOnce || ch.flags.craftedOnce;
                    state.flags.heldRepairKit = ch.flags.heldRepairKit;
                    state.flags.routeChoiceMade = ch.flags.routeChoiceMade;
                    if (!string.IsNullOrEmpty(ch.flags.routeChoice))
                        state.routeChoice = ch.flags.routeChoice;
                    state.flags.pendingLootClaimed = ch.flags.pendingLootClaimed;
                    state.flags.frontierBossWon = ch.flags.frontierBossWon;
                }
            }
            return Normalize(state);
        }

        public static void BackfillFlags(QuestStateV2 state, IQuestWorldQuery world)
        {
            if (state?.flags == null) return;
            var f = state.flags;
            if (world != null)
            {
                if (world.DeckHasMember) f.formationReady = true;
                if (AnyRegionStage(world, 1)) f.firstBattleWon = true;
                if (world.OwnsCharacter("Cole")) f.emergencyRecruitDone = true;
                if (world.RegionStage("sec01_outer_belt") >= 1) f.outerCleanupWon = true;
                if (world.BodyState("body_mining_spur") >= 1) f.miningSignalScanned = true;
                if (world.RegionStage("sec01_mining_spur") >= 1) f.miningSpurWon = true;
                if (world.ItemCount("con_repair_kit") >= 1) f.heldRepairKit = true;
                if (world.RegionBeacon("sec01_frontier_boss")) f.frontierBossWon = true;
                if (world.RegionStage("sec01_abyssal_edge") >= 1) f.abyssEdgeWon = true;
                if (world.LinesBuilt >= 1) f.productionLineBuilt = true;
                if (world.LineMaxTier >= 2) f.midLineTierUpgraded = true;
                if (world.ModuleSum >= QuestTuning.MidModuleLevelTarget) f.midModulesPushed = true;
            }
            if (LegacyQuestBridge.IsLegacyClaimed(state, QuestIds.ChPrologue))
                f.prologueWon = true;
        }

        public static List<QuestRewardV2> RewardsDue(QuestDefV2 def, QuestRecord rec)
        {
            var list = new List<QuestRewardV2>();
            if (def?.rewards == null) return list;
            var granted = new HashSet<string>(StringComparer.Ordinal);
            if (rec?.grantedLegacyIds != null)
                foreach (var id in rec.grantedLegacyIds)
                    if (!string.IsNullOrEmpty(id)) granted.Add(id);
            foreach (var reward in def.rewards)
            {
                if (reward == null) continue;
                if (!string.IsNullOrEmpty(reward.sourceLegacyId) && granted.Contains(reward.sourceLegacyId))
                    continue;
                list.Add(reward);
            }
            return list;
        }

        public static QuestState ExportV1(QuestStateV2 v2, QuestCatalogFileV2 catalog)
        {
            var v1 = CreateDefaultV1();
            if (v2 == null) return v1;
            v1.flags = CloneFlags(v2.flags);
            v1.playedDialogueIds = new List<string>(v2.playedDialogueIds ?? new List<string>());
            v1.completedGuideIds = new List<string>(v2.completedGuideIds ?? new List<string>());
            v1.routeChoice = v2.routeChoice ?? "";
            v1.chapterSkipped = v2.chapterSkipped;
            v1.claimedIds = new List<string>(v2.legacyClaimedIds ?? new List<string>());
            v1.completedIds = new List<string>(v1.claimedIds);
            v1.onboardingComplete = LegacyQuestBridge.IsOnboardingChainComplete(v2);
            v1.activeOnboardingId = LegacyQuestBridge.ActiveOnboardingId(v2);
            v1.activeStoryId = LegacyQuestBridge.ActiveStoryId(v2, catalog);
            v1.chapterComplete = v1.chapterSkipped;
            if (catalog?.quests != null && v2.records != null)
            {
                foreach (var rec in v2.records)
                {
                    var def = FindDef(catalog, rec?.id);
                    if (def == null || !def.repeatable || def.legacyIds == null || def.legacyIds.Count == 0) continue;
                    string legacy = def.legacyIds[0];
                    int count = 0;
                    if (rec.counters != null)
                        foreach (var c in rec.counters)
                            if (c != null) count = Math.Max(count, c.value);
                    if (count > 0)
                        v1.loops.Add(new QuestLoopProgress { questId = legacy, count = count });
                    if (rec.status == (int)QuestLifecycle.Active || rec.status == (int)QuestLifecycle.Completable)
                        v1.activeLoopIds.Add(legacy);
                }
            }
            if (v2.trackedIds != null && catalog?.quests != null)
            {
                foreach (var id in v2.trackedIds)
                {
                    var def = FindDef(catalog, id);
                    string legacy = def?.legacyIds != null && def.legacyIds.Count > 0 ? def.legacyIds[0] : id;
                    if (!string.IsNullOrEmpty(legacy) && !v1.trackedIds.Contains(legacy))
                        v1.trackedIds.Add(legacy);
                }
            }
            v1.count = v1.claimedIds.Count;
            return Normalize(v1);
        }

        public static string CanonicalJson(QuestState v1)
        {
            v1 = Normalize(v1);
            var sb = new StringBuilder();
            sb.Append('{');
            Write(sb, "schema", v1.schema); sb.Append(',');
            WriteArr(sb, "claimedIds", v1.claimedIds); sb.Append(',');
            WriteArr(sb, "completedIds", v1.completedIds); sb.Append(',');
            WriteArr(sb, "completedGuideIds", v1.completedGuideIds); sb.Append(',');
            WriteArr(sb, "playedDialogueIds", v1.playedDialogueIds); sb.Append(',');
            sb.Append("\"loops\":[");
            for (int i = 0; i < v1.loops.Count; i++)
            {
                if (i > 0) sb.Append(',');
                var loop = v1.loops[i] ?? new QuestLoopProgress();
                sb.Append("{\"questId\":"); Quote(sb, loop.questId ?? "");
                sb.Append(",\"count\":"); sb.Append(loop.count.ToString(CultureInfo.InvariantCulture));
                sb.Append('}');
            }
            sb.Append("],");
            WriteArr(sb, "activeLoopIds", v1.activeLoopIds); sb.Append(',');
            WriteArr(sb, "trackedIds", v1.trackedIds); sb.Append(',');
            Write(sb, "activeOnboardingId", v1.activeOnboardingId); sb.Append(',');
            Write(sb, "activeStoryId", v1.activeStoryId); sb.Append(',');
            Write(sb, "routeChoice", v1.routeChoice); sb.Append(',');
            sb.Append("\"onboardingComplete\":"); sb.Append(v1.onboardingComplete ? "true" : "false"); sb.Append(',');
            sb.Append("\"chapterComplete\":"); sb.Append(v1.chapterComplete ? "true" : "false"); sb.Append(',');
            sb.Append("\"chapterSkipped\":"); sb.Append(v1.chapterSkipped ? "true" : "false"); sb.Append(',');
            sb.Append("\"flags\":"); AppendFlags(sb, v1.flags); sb.Append(',');
            sb.Append("\"count\":"); sb.Append(v1.claimedIds.Count.ToString(CultureInfo.InvariantCulture));
            sb.Append('}');
            return sb.ToString();
        }

        public static string Sha1Hex(string text)
        {
            using (var sha = SHA1.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? ""));
                var sb = new StringBuilder(bytes.Length * 2);
                foreach (var b in bytes) sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }

        public static string LoopCounterKey(QuestDefV2 def)
        {
            try
            {
                var node = CondParser.Parse(def?.goal ?? "");
                return FindCounterKey(node);
            }
            catch
            {
                return "";
            }
        }

        public static int LoopTarget(QuestDefV2 def)
        {
            try
            {
                var node = CondParser.Parse(def?.goal ?? "");
                return FindTarget(node);
            }
            catch
            {
                return 1;
            }
        }

        public static int LoopCount(QuestState v1, string legacyId)
        {
            if (v1?.loops == null || string.IsNullOrEmpty(legacyId)) return 0;
            foreach (var loop in v1.loops)
                if (loop != null && loop.questId == legacyId) return Math.Max(0, loop.count);
            return 0;
        }

        public static QuestDefV2 FindDef(QuestCatalogFileV2 catalog, string id)
        {
            if (catalog?.quests == null || string.IsNullOrEmpty(id)) return null;
            foreach (var q in catalog.quests)
                if (q != null && q.id == id) return q;
            return null;
        }

        public static QuestRecord FindRecord(QuestStateV2 state, string id) =>
            LegacyQuestBridge.FindRecord(state, id);

        private static List<string> MapTracked(List<string> legacyTracked, QuestCatalogFileV2 catalog, QuestStateV2 v2)
        {
            var result = new List<string>();
            if (legacyTracked == null || catalog?.quests == null) return result;
            foreach (var legacy in legacyTracked)
            {
                if (string.IsNullOrEmpty(legacy)) continue;
                string mapped = null;
                foreach (var q in catalog.quests)
                {
                    if (q?.legacyIds == null) continue;
                    if (q.legacyIds.Contains(legacy)) { mapped = q.id; break; }
                }
                if (string.IsNullOrEmpty(mapped) || result.Contains(mapped)) continue;
                var rec = FindRecord(v2, mapped);
                var status = rec == null ? QuestLifecycle.Hidden : (QuestLifecycle)rec.status;
                if (status != QuestLifecycle.Active && status != QuestLifecycle.Completable) continue;
                result.Add(mapped);
                if (result.Count >= QuestBoardRules.MaxTracked) break;
            }
            return result;
        }

        private static List<string> FirstActiveMain(QuestStateV2 v2, QuestCatalogFileV2 catalog)
        {
            var list = new List<string>();
            if (catalog?.quests == null) return list;
            QuestDefV2 best = null;
            foreach (var q in catalog.quests)
            {
                if (q == null || q.category != "Main") continue;
                var rec = FindRecord(v2, q.id);
                if (rec == null) continue;
                var status = (QuestLifecycle)rec.status;
                if (status != QuestLifecycle.Active && status != QuestLifecycle.Completable && status != QuestLifecycle.Available)
                    continue;
                if (best == null || q.priority > best.priority) best = q;
            }
            if (best != null) list.Add(best.id);
            return list;
        }

        private static bool AnyActive(List<string> src, HashSet<string> active)
        {
            if (src == null) return false;
            foreach (var id in src)
                if (!string.IsNullOrEmpty(id) && active.Contains(id)) return true;
            return false;
        }

        private static bool AnyRegionStage(IQuestWorldQuery world, int min)
        {
            // Known P1 regions; unknown IDs safely return 0.
            string[] regions =
            {
                "sec01_outer_belt", "sec01_mining_spur", "sec01_quantum_rift",
                "sec01_abyssal_edge", "sec01_convoy_lane", "sec01_frontier_boss"
            };
            foreach (var r in regions)
                if (world.RegionStage(r) >= min) return true;
            return false;
        }

        private static string FindCounterKey(CondNode node)
        {
            if (node == null) return "";
            if (node.Kind == CondKind.Call && node.Text != null)
            {
                string arg = node.Args != null && node.Args.Count > 0 ? node.Args[0].Text : "";
                if (node.Text == "qc.gather") return QuestCounterKeys.Gather(arg);
                if (node.Text == "qc.gatherIn") return QuestCounterKeys.GatherIn(arg);
                if (node.Text == "qc.farm") return QuestCounterKeys.Farm(arg);
                if (node.Text == "qc.craft") return QuestCounterKeys.Craft(arg);
                if (node.Text == "qc.trades") return QuestCounterKeys.Trades;
            }
            var key = FindCounterKey(node.Left);
            if (!string.IsNullOrEmpty(key)) return key;
            key = FindCounterKey(node.Right);
            if (!string.IsNullOrEmpty(key)) return key;
            if (node.Args != null)
                foreach (var a in node.Args)
                {
                    key = FindCounterKey(a);
                    if (!string.IsNullOrEmpty(key)) return key;
                }
            return "";
        }

        private static int FindTarget(CondNode node)
        {
            if (node == null) return 1;
            if (node.Kind == CondKind.Binary && (node.Text == ">=" || node.Text == ">" || node.Text == "==")
                && node.Right != null && node.Right.Kind == CondKind.Literal)
                return Math.Max(1, (int)node.Right.Number);
            int t = FindTarget(node.Left);
            if (t > 1) return t;
            t = FindTarget(node.Right);
            if (t > 1) return t;
            if (node.Args != null)
                foreach (var a in node.Args)
                {
                    t = FindTarget(a);
                    if (t > 1) return t;
                }
            return 1;
        }

        private static List<string> UniqueSorted(List<string> src)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (src != null)
                foreach (var id in src)
                    if (!string.IsNullOrEmpty(id)) set.Add(id);
            var list = new List<string>(set);
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        private static void MergeIds(List<string> dest, List<string> src)
        {
            if (dest == null || src == null) return;
            foreach (var id in src)
                if (!string.IsNullOrEmpty(id) && !dest.Contains(id)) dest.Add(id);
        }

        public static QuestFlags CloneFlags(QuestFlags src)
        {
            var d = new QuestFlags();
            if (src == null) return d;
            d.formationReady = src.formationReady;
            d.firstBattleWon = src.firstBattleWon;
            d.gatherStartedOrLooted = src.gatherStartedOrLooted;
            d.craftedOnce = src.craftedOnce;
            d.shopTradedOnce = src.shopTradedOnce;
            d.prologueWon = src.prologueWon;
            d.emergencyRecruitDone = src.emergencyRecruitDone;
            d.chapterFormationReady = src.chapterFormationReady;
            d.formationLessonSeen = src.formationLessonSeen;
            d.coleFrontAdjusted = src.coleFrontAdjusted;
            d.outerCleanupWon = src.outerCleanupWon;
            d.miningSignalScanned = src.miningSignalScanned;
            d.miningSpurWon = src.miningSpurWon;
            d.strategyCompareShown = src.strategyCompareShown;
            d.gatherCycleSettled = src.gatherCycleSettled;
            d.heldRepairKit = src.heldRepairKit;
            d.routeChoiceMade = src.routeChoiceMade;
            d.riftBeaconRestored = src.riftBeaconRestored;
            d.pendingLootClaimed = src.pendingLootClaimed;
            d.frontierBossWon = src.frontierBossWon;
            d.abyssEdgeWon = src.abyssEdgeWon;
            d.productionLineBuilt = src.productionLineBuilt;
            d.midLineTierUpgraded = src.midLineTierUpgraded;
            d.midStaticCleared = src.midStaticCleared;
            d.midModulesPushed = src.midModulesPushed;
            d.midRationPrepped = src.midRationPrepped;
            d.rareStocked = src.rareStocked;
            d.midOverchargeCleared = src.midOverchargeCleared;
            d.midEchoCleared = src.midEchoCleared;
            d.secondSignalHeard = src.secondSignalHeard;
            return d;
        }

        private static void Write(StringBuilder sb, string name, string value)
        {
            Quote(sb, name);
            sb.Append(':');
            Quote(sb, value ?? "");
        }

        private static void WriteArr(StringBuilder sb, string name, List<string> list)
        {
            Quote(sb, name);
            sb.Append('[');
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    Quote(sb, list[i] ?? "");
                }
            }
            sb.Append(']');
        }

        private static void Quote(StringBuilder sb, string s)
        {
            sb.Append('"');
            if (s != null)
            {
                foreach (var c in s)
                {
                    if (c == '"' || c == '\\') sb.Append('\\');
                    sb.Append(c);
                }
            }
            sb.Append('"');
        }

        private static void AppendFlags(StringBuilder sb, QuestFlags f)
        {
            f ??= new QuestFlags();
            sb.Append('{');
            bool first = true;
            void Flag(string name, bool value)
            {
                if (!first) sb.Append(',');
                first = false;
                Quote(sb, name);
                sb.Append(':');
                sb.Append(value ? "true" : "false");
            }
            Flag("formationReady", f.formationReady);
            Flag("firstBattleWon", f.firstBattleWon);
            Flag("gatherStartedOrLooted", f.gatherStartedOrLooted);
            Flag("craftedOnce", f.craftedOnce);
            Flag("shopTradedOnce", f.shopTradedOnce);
            Flag("prologueWon", f.prologueWon);
            Flag("emergencyRecruitDone", f.emergencyRecruitDone);
            Flag("chapterFormationReady", f.chapterFormationReady);
            Flag("formationLessonSeen", f.formationLessonSeen);
            Flag("coleFrontAdjusted", f.coleFrontAdjusted);
            Flag("outerCleanupWon", f.outerCleanupWon);
            Flag("miningSignalScanned", f.miningSignalScanned);
            Flag("miningSpurWon", f.miningSpurWon);
            Flag("strategyCompareShown", f.strategyCompareShown);
            Flag("gatherCycleSettled", f.gatherCycleSettled);
            Flag("heldRepairKit", f.heldRepairKit);
            Flag("routeChoiceMade", f.routeChoiceMade);
            Flag("riftBeaconRestored", f.riftBeaconRestored);
            Flag("pendingLootClaimed", f.pendingLootClaimed);
            Flag("frontierBossWon", f.frontierBossWon);
            Flag("abyssEdgeWon", f.abyssEdgeWon);
            Flag("productionLineBuilt", f.productionLineBuilt);
            Flag("midLineTierUpgraded", f.midLineTierUpgraded);
            Flag("midStaticCleared", f.midStaticCleared);
            Flag("midModulesPushed", f.midModulesPushed);
            Flag("midRationPrepped", f.midRationPrepped);
            Flag("rareStocked", f.rareStocked);
            Flag("midOverchargeCleared", f.midOverchargeCleared);
            Flag("midEchoCleared", f.midEchoCleared);
            Flag("secondSignalHeard", f.secondSignalHeard);
            sb.Append('}');
        }
    }

    [Serializable]
    public sealed class OnboardingMirror
    {
        public bool chainCompleted;
        public string activeStepId = "";
        public List<string> claimedStepIds = new List<string>();
        public List<string> completedStepIds = new List<string>();
        public List<string> completedGuideIds = new List<string>();
        public QuestFlags flags;
    }

    [Serializable]
    public sealed class ChapterMirror
    {
        public bool chapterCompleted;
        public bool chapterSkipped;
        public string activeStepId = "";
        public List<string> claimedStepIds = new List<string>();
        public List<string> completedStepIds = new List<string>();
        public List<string> completedGuideIds = new List<string>();
        public ChapterMirrorFlags flags;
    }

    [Serializable]
    public sealed class ChapterMirrorFlags
    {
        public bool prologueWon;
        public bool emergencyRecruitDone;
        public bool formationReady;
        public bool outerCleanupWon;
        public bool miningSignalScanned;
        public bool miningSpurWon;
        public bool strategyCompareShown;
        public bool gatherCycleSettled;
        public bool craftedOnce;
        public bool heldRepairKit;
        public bool routeChoiceMade;
        public string routeChoice = "";
        public bool pendingLootClaimed;
        public bool frontierBossWon;
    }
}
