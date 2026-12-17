using System.Collections.Generic;

namespace Assets.Resources.Scripts.Quest.Domain.Ui
{
    /// <summary>Pure claim feedback decision shared by every quest-board claim surface.</summary>
    public sealed class QuestClaimRewardLine
    {
        public QuestRewardIconKind Kind;
        public string ItemDefId = "";
        public string IconKey = "";
        public int Quantity;
        public int Quality;
    }

    public sealed class QuestClaimFeedback
    {
        public bool ShowRewardPopup;
        public string SnackbarText = "";
        public readonly List<QuestClaimRewardLine> RewardLines = new List<QuestClaimRewardLine>();
    }

    public static class QuestClaimFeedbackRules
    {
        /// <summary>Success always opens the reward modal; failure stays a snackbar.</summary>
        public static QuestClaimFeedback Build(QuestCommandResult result, QuestCardView card)
        {
            var feedback = new QuestClaimFeedback();
            if (result == null || !result.Success)
            {
                feedback.SnackbarText = result?.Message ?? "";
                return feedback;
            }

            feedback.ShowRewardPopup = true;
            var rewards = card?.Rewards;
            if (rewards == null) return feedback;

            // Do not use the card-row cap here: the claim modal must account for every reward.
            foreach (var reward in rewards)
            {
                var chip = QuestRewardDisplayRules.Map(reward);
                if (chip == null) continue;
                feedback.RewardLines.Add(new QuestClaimRewardLine
                {
                    Kind = chip.Kind,
                    ItemDefId = chip.ItemDefId,
                    IconKey = chip.IconKey,
                    Quantity = chip.Count,
                    Quality = reward.quality
                });
            }

            return feedback;
        }
    }
}
