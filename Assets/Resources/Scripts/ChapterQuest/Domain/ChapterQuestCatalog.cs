using System.Collections.Generic;
using Assets.Resources.Scripts.Quest.Domain;

namespace Assets.Resources.Scripts.ChapterQuest.Domain
{
    /// <summary>
    /// Compatibility projection of story quests. Authoritative table is <see cref="QuestCatalog"/>.
    /// Do not duplicate rewards or hints here.
    /// </summary>
    public static class ChapterQuestCatalog
    {
        public const string ChapterId = "chapter_v1";
        public const string StepPrologue = QuestIds.ChPrologue;
        public const string StepRecruitCole = QuestIds.ChRecruitCole;
        public const string StepFormation = QuestIds.ChFormation;
        public const string StepOuterCleanup = QuestIds.ChOuterCleanup;
        public const string StepScanSignal = QuestIds.ChScanSignal;
        public const string StepMiningSpur = QuestIds.ChMiningSpur;
        public const string StepIdleGather = QuestIds.ChIdleGather;
        public const string StepHullLeak = QuestIds.ChHullLeak;
        public const string StepTwoRoutes = QuestIds.ChTwoRoutes;
        public const string StepExpeditionPrep = QuestIds.ChExpeditionPrep;
        public const string StepOpenTheLock = QuestIds.ChOpenTheLock;

        private static List<ChapterQuestStepDef> _cache;

        public static IReadOnlyList<ChapterQuestStepDef> All
        {
            get
            {
                EnsureCache();
                return _cache;
            }
        }

        public static ChapterQuestStepDef Get(string stepId)
        {
            if (string.IsNullOrEmpty(stepId)) return null;
            foreach (var s in All)
            {
                if (s != null && s.stepId == stepId)
                    return s;
            }

            return null;
        }

        public static ChapterQuestStepDef NextAfter(string stepId)
        {
            ChapterQuestStepDef found = null;
            foreach (var s in All)
            {
                if (s == null) continue;
                if (found != null)
                    return s;
                if (s.stepId == stepId)
                    found = s;
            }

            return null;
        }

        private static void EnsureCache()
        {
            if (_cache != null) return;
            _cache = new List<ChapterQuestStepDef>(11);
            foreach (var def in QuestCatalog.OfType(QuestType.Story))
            {
                if (def == null) continue;
                _cache.Add(FromQuest(def));
            }
        }

        private static ChapterQuestStepDef FromQuest(QuestDef def) =>
            new ChapterQuestStepDef
            {
                stepId = def.questId,
                order = def.order,
                titleEn = def.titleEn,
                titleZh = def.titleZh,
                hintEn = def.hintEn,
                hintZh = def.hintZh,
                targetScreen = def.targetScreen,
                dialogueIdOnStart = def.dialogueIdOnStart,
                dialogueIdOnClaim = def.dialogueIdOnClaim,
                linkedOnboardingStepId = def.linkedOnboardingStepId,
                rewards = MapRewards(def.rewards)
            };

        private static ChapterQuestRewardGrant[] MapRewards(QuestRewardGrant[] rewards)
        {
            if (rewards == null || rewards.Length == 0)
                return System.Array.Empty<ChapterQuestRewardGrant>();
            var mapped = new ChapterQuestRewardGrant[rewards.Length];
            for (int i = 0; i < rewards.Length; i++)
            {
                var r = rewards[i];
                mapped[i] = r == null
                    ? new ChapterQuestRewardGrant()
                    : new ChapterQuestRewardGrant
                    {
                        kind = r.kind,
                        credits = r.credits,
                        itemDefId = r.itemDefId,
                        quantity = r.quantity,
                        quality = r.quality
                    };
            }

            return mapped;
        }
    }
}
