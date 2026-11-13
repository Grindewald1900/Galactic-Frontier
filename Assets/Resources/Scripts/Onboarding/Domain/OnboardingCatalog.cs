using System.Collections.Generic;
using Assets.Resources.Scripts.Quest.Domain;

namespace Assets.Resources.Scripts.Onboarding.Domain
{
    /// <summary>
    /// Compatibility projection of onboarding quests. Authoritative table is <see cref="QuestCatalog"/>.
    /// Do not duplicate rewards or hints here.
    /// </summary>
    public static class OnboardingCatalog
    {
        public const string ChainId = "onboarding_v1";
        public const string StepFormation = QuestIds.ObFormation;
        public const string StepFirstBattle = QuestIds.ObFirstBattle;
        public const string StepGather = QuestIds.ObGather;
        public const string StepCraft = QuestIds.ObCraft;
        public const string StepNpcShop = QuestIds.ObNpcShop;

        private static List<OnboardingStepDef> _cache;

        public static IReadOnlyList<OnboardingStepDef> All
        {
            get
            {
                EnsureCache();
                return _cache;
            }
        }

        public static OnboardingStepDef Get(string stepId)
        {
            if (string.IsNullOrEmpty(stepId)) return null;
            foreach (var s in All)
            {
                if (s != null && s.stepId == stepId)
                    return s;
            }

            return null;
        }

        public static OnboardingStepDef NextAfter(string stepId)
        {
            var current = Get(stepId);
            if (current == null) return null;
            foreach (var s in All)
            {
                if (s != null && s.order == current.order + 1)
                    return s;
            }

            return null;
        }

        private static void EnsureCache()
        {
            if (_cache != null) return;
            _cache = new List<OnboardingStepDef>(5);
            foreach (var def in QuestCatalog.OfType(QuestType.Onboarding))
            {
                if (def == null) continue;
                _cache.Add(FromQuest(def));
            }
        }

        private static OnboardingStepDef FromQuest(QuestDef def) =>
            new OnboardingStepDef
            {
                stepId = def.questId,
                order = def.order,
                titleEn = def.titleEn,
                titleZh = def.titleZh,
                hintEn = def.hintEn,
                hintZh = def.hintZh,
                targetScreen = def.targetScreen,
                rewards = MapRewards(def.rewards)
            };

        private static OnboardingRewardGrant[] MapRewards(QuestRewardGrant[] rewards)
        {
            if (rewards == null || rewards.Length == 0)
                return System.Array.Empty<OnboardingRewardGrant>();
            var mapped = new OnboardingRewardGrant[rewards.Length];
            for (int i = 0; i < rewards.Length; i++)
            {
                var r = rewards[i];
                mapped[i] = r == null
                    ? new OnboardingRewardGrant()
                    : new OnboardingRewardGrant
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
