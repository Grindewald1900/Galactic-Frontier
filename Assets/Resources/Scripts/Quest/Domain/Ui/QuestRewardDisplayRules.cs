using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Economy.Domain;

namespace Assets.Resources.Scripts.Quest.Domain
{
    public enum QuestRewardIconKind { Item, Credits, Xp, Unknown }

    /// <summary>One reward as drawn on a quest card: icon source plus a "×N" count.</summary>
    public sealed class QuestRewardChip
    {
        public QuestRewardIconKind Kind;
        /// <summary>Item def id for <see cref="QuestRewardIconKind.Item"/>; empty otherwise.</summary>
        public string ItemDefId = "";
        /// <summary>Placeholder icon key (Resources/Images/Placeholder) used when no item art resolves.</summary>
        public string IconKey = "";
        public int Count;
        public string CountText = "";
    }

    /// <summary>Maps <see cref="QuestRewardV2"/> entries to card reward chips (icon key + count text).</summary>
    public static class QuestRewardDisplayRules
    {
        public const string CreditsIconKey = "res_credits";
        public const string XpIconKey = "ui_reward";
        public const string UnknownIconKey = "item_generic";
        public const string CountPrefix = "×";
        public const int DefaultMaxChips = 4;

        public static string CountText(int count) => CountPrefix + Math.Max(1, count);

        /// <summary>Null when the reward grants nothing visible (e.g. zero credits).</summary>
        public static QuestRewardChip Map(QuestRewardV2 reward)
        {
            if (reward == null)
                return null;
            string kind = (reward.kind ?? "").Trim().ToLowerInvariant();

            if (kind == "credits" || (kind.Length == 0 && reward.credits > 0))
            {
                if (reward.credits <= 0)
                    return null;
                return Chip(QuestRewardIconKind.Credits, "", CreditsIconKey, reward.credits);
            }

            if (kind == "xp" || kind == "exp")
            {
                int xp = reward.quantity > 0 ? reward.quantity : reward.credits;
                return xp > 0 ? Chip(QuestRewardIconKind.Xp, "", XpIconKey, xp) : null;
            }

            if (kind == "item" && !string.IsNullOrEmpty(reward.itemDefId))
            {
                var def = ItemCatalog.Get(reward.itemDefId);
                var icon = def != null && !string.IsNullOrEmpty(def.icon) ? def.icon : UnknownIconKey;
                return Chip(QuestRewardIconKind.Item, reward.itemDefId, icon, Math.Max(1, reward.quantity));
            }

            return Chip(QuestRewardIconKind.Unknown, "", UnknownIconKey, Math.Max(1, reward.quantity));
        }

        /// <summary>Visible chips in catalog order, capped at <paramref name="max"/>.</summary>
        public static List<QuestRewardChip> Build(IReadOnlyList<QuestRewardV2> rewards, int max = DefaultMaxChips)
        {
            var list = new List<QuestRewardChip>();
            if (rewards == null || max <= 0)
                return list;
            foreach (var reward in rewards)
            {
                var chip = Map(reward);
                if (chip == null)
                    continue;
                list.Add(chip);
                if (list.Count >= max)
                    break;
            }
            return list;
        }

        private static QuestRewardChip Chip(QuestRewardIconKind kind, string defId, string iconKey, int count) =>
            new QuestRewardChip
            {
                Kind = kind,
                ItemDefId = defId ?? "",
                IconKey = iconKey,
                Count = count,
                CountText = CountText(count)
            };
    }
}
