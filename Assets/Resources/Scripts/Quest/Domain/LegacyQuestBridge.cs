using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Quest.Domain
{
    /// <summary>Pure C# compatibility view of v1 quest IDs, gates, and flags from a v2 state (§1.4 / §2.6).</summary>
    public static class LegacyQuestBridge
    {
        public static readonly string[] OnboardingOrder =
        {
            QuestIds.ObFormation, QuestIds.ObFirstBattle, QuestIds.ObGather, QuestIds.ObCraft, QuestIds.ObNpcShop
        };

        public static readonly string[] FeatureUnlockRequiredIds =
        {
            QuestIds.ObFormation, QuestIds.ObFirstBattle, QuestIds.ChPrologue, QuestIds.ObGather, QuestIds.ObCraft
        };

        public static readonly string[] DeckUnlockIds =
        {
            QuestIds.ChOpenTheLock, QuestIds.ChLineOnline, QuestIds.ChSecondSignal
        };

        public static HashSet<string> UnionLegacy(QuestStateV2 state)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (state == null) return set;
            AddAll(set, state.legacyClaimedIds);
            AddAll(set, state.legacyGateIds);
            return set;
        }

        public static bool IsLegacyClaimed(QuestStateV2 state, string id)
        {
            if (state == null || string.IsNullOrEmpty(id)) return false;
            return Contains(state.legacyClaimedIds, id) || Contains(state.legacyGateIds, id);
        }

        public static string LinkedOnboarding(string legacyId, QuestCatalogFileV2 catalog = null)
        {
            if (string.IsNullOrEmpty(legacyId)) return "";
            var def = QuestCatalog.Get(legacyId);
            if (def != null && !string.IsNullOrEmpty(def.linkedOnboardingStepId))
                return def.linkedOnboardingStepId;
            if (catalog?.quests != null)
            {
                foreach (var quest in catalog.quests)
                {
                    if (quest?.unlockEffects == null) continue;
                    bool claims = false;
                    string gate = "";
                    foreach (var effect in quest.unlockEffects)
                    {
                        if (effect == null) continue;
                        if (effect.type == "legacyClaim" && effect.id == legacyId) claims = true;
                        if (effect.type == "legacyGate" && !string.IsNullOrEmpty(effect.id)) gate = effect.id;
                    }
                    if (claims && !string.IsNullOrEmpty(gate) && gate != legacyId) return gate;
                }
            }
            return "";
        }

        public static List<string> ToOnboardingClaimed(QuestStateV2 state)
        {
            return FilterPrefix(UnionLegacy(state), "ob_");
        }

        public static List<string> ToChapterClaimed(QuestStateV2 state)
        {
            var list = new List<string>();
            foreach (var id in UnionLegacy(state))
            {
                if (id != null && (id.StartsWith("ch1_", StringComparison.Ordinal) ||
                                   id.StartsWith("ch4_", StringComparison.Ordinal) ||
                                   id.StartsWith("ch5_", StringComparison.Ordinal) ||
                                   id.StartsWith("ch6_", StringComparison.Ordinal)))
                    list.Add(id);
            }
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        public static bool IsOnboardingChainComplete(QuestStateV2 state)
        {
            var union = UnionLegacy(state);
            foreach (var id in OnboardingOrder)
                if (!union.Contains(id)) return false;
            return true;
        }

        public static string ActiveOnboardingId(QuestStateV2 state)
        {
            var union = UnionLegacy(state);
            foreach (var id in OnboardingOrder)
                if (!union.Contains(id)) return id;
            return "";
        }

        public static string ActiveStoryId(QuestStateV2 state, QuestCatalogFileV2 catalog)
        {
            if (state == null || catalog?.quests == null) return "";
            QuestDefV2 best = null;
            QuestRecord bestRec = null;
            foreach (var quest in catalog.quests)
            {
                if (quest == null || quest.category != "Main") continue;
                if (!HasCh1Legacy(quest)) continue;
                var rec = FindRecord(state, quest.id);
                if (rec == null) continue;
                var status = (QuestLifecycle)rec.status;
                if (status != QuestLifecycle.Available && status != QuestLifecycle.Active && status != QuestLifecycle.Completable)
                    continue;
                if (best == null || quest.priority > best.priority)
                {
                    best = quest;
                    bestRec = rec;
                }
            }
            if (best == null) return "";
            return FirstCh1Legacy(best);
        }

        public static HashSet<string> FeatureUnlockClaimedIds(QuestStateV2 state, QuestCatalogFileV2 catalog)
        {
            var set = UnionLegacy(state);
            // Mirror v1 FeatureUnlockService.BuildContext: a claimed story id also counts as its linked onboarding step.
            var extra = new List<string>();
            foreach (var id in set)
            {
                var linked = LinkedOnboarding(id, catalog);
                if (!string.IsNullOrEmpty(linked)) extra.Add(linked);
            }
            foreach (var id in extra) set.Add(id);
            return set;
        }

        /// <summary>Required-step IDs that a FeatureUnlock / AvatarFrame gate would consider met.</summary>
        public static HashSet<string> MetRequiredSteps(QuestStateV2 state, QuestCatalogFileV2 catalog)
        {
            return FeatureUnlockClaimedIds(state, catalog);
        }

        public static bool HasCh1Legacy(QuestDefV2 quest)
        {
            if (quest?.legacyIds == null) return false;
            foreach (var id in quest.legacyIds)
                if (id != null && id.StartsWith("ch1_", StringComparison.Ordinal)) return true;
            return false;
        }

        public static string FirstCh1Legacy(QuestDefV2 quest)
        {
            if (quest?.legacyIds == null) return "";
            foreach (var id in quest.legacyIds)
                if (id != null && id.StartsWith("ch1_", StringComparison.Ordinal)) return id;
            return "";
        }

        public static QuestRecord FindRecord(QuestStateV2 state, string id)
        {
            if (state?.records == null || string.IsNullOrEmpty(id)) return null;
            foreach (var rec in state.records)
                if (rec != null && rec.id == id) return rec;
            return null;
        }

        private static void AddAll(HashSet<string> set, List<string> ids)
        {
            if (ids == null) return;
            foreach (var id in ids)
                if (!string.IsNullOrEmpty(id)) set.Add(id);
        }

        private static bool Contains(List<string> list, string id)
        {
            if (list == null) return false;
            foreach (var item in list)
                if (item == id) return true;
            return false;
        }

        private static List<string> FilterPrefix(HashSet<string> source, string prefix)
        {
            var list = new List<string>();
            foreach (var id in source)
                if (id != null && id.StartsWith(prefix, StringComparison.Ordinal)) list.Add(id);
            list.Sort(StringComparer.Ordinal);
            return list;
        }
    }

    public static class LegacyIds
    {
        public static readonly string[] AllOnboarding = LegacyQuestBridge.OnboardingOrder;

        public static readonly string[] AllStory =
        {
            QuestIds.ChPrologue, QuestIds.ChRecruitCole, QuestIds.ChFormation, QuestIds.ChOuterCleanup,
            QuestIds.ChScanSignal, QuestIds.ChMiningSpur, QuestIds.ChIdleGather, QuestIds.ChHullLeak,
            QuestIds.ChTwoRoutes, QuestIds.ChExpeditionPrep, QuestIds.ChOpenTheLock,
            QuestIds.ChSecondSpur, QuestIds.ChAbyssEdge, QuestIds.ChAbyssBeacon, QuestIds.ChLineOnline,
            QuestIds.ChLineTier, QuestIds.ChStaticClear, QuestIds.ChModulePush, QuestIds.ChRationPrep,
            QuestIds.ChRareStock, QuestIds.ChOverchargeClear, QuestIds.ChEchoScout, QuestIds.ChSecondSignal
        };

        public static bool IsKnown(string id)
        {
            if (string.IsNullOrEmpty(id) || id.StartsWith("body_", StringComparison.Ordinal)) return false;
            foreach (var field in typeof(QuestIds).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                if (field.IsLiteral && !field.IsInitOnly && field.FieldType == typeof(string))
                {
                    var value = field.GetRawConstantValue() as string;
                    if (value == id && !value.StartsWith("body_", StringComparison.Ordinal)) return true;
                }
            }
            return false;
        }

        public static string LinkedGate(string claimedId, QuestCatalogFileV2 catalog = null) =>
            LegacyQuestBridge.LinkedOnboarding(claimedId, catalog);
    }
}
