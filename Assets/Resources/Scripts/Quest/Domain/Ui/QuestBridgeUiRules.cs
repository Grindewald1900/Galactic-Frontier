using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Quest.Domain
{
    /// <summary>One Bridge category entry: icon + name + red dot + "可领 n".</summary>
    public struct QuestBridgeEntry
    {
        public QuestCategory Category;
        public bool RedDot;
        public int Claimable;
        public bool Locked;
        public bool ShowClaimable => Claimable > 0;
    }

    /// <summary>
    /// Pure U3 rules (P1 spec §5.5): the Bridge replaces the old board + claim-all with five category entries and a
    /// read-only 当前主线 card.
    /// </summary>
    public static class QuestBridgeUiRules
    {
        /// <summary>Entries for the visible categories in tab order.</summary>
        public static List<QuestBridgeEntry> Entries(Func<QuestCategory, QuestCategoryView> getView)
        {
            var list = new List<QuestBridgeEntry>();
            if (getView == null) return list;
            foreach (var c in QuestBoardUiRules.TabOrder)
            {
                var v = getView(c);
                list.Add(new QuestBridgeEntry {
                    Category = c,
                    RedDot = v != null && v.RedDot && v.Visible,
                    Claimable = v != null && v.Visible ? Math.Max(0, v.Completable) : 0,
                    Locked = v == null || !v.Visible
                });
            }
            return list;
        }

        /// <summary>Headline card shows only Main quests that are live (Available / Active / Completable).</summary>
        public static bool ShowHeadline(QuestCardView card) =>
            card != null && card.Category == QuestCategory.Main &&
            (card.Lifecycle == QuestLifecycle.Available || card.Lifecycle == QuestLifecycle.Active ||
             card.Lifecycle == QuestLifecycle.Completable);

        /// <summary>Nav-rail / tab badge: any category red dot.</summary>
        public static bool AnyRedDot(IReadOnlyList<QuestBridgeEntry> entries)
        {
            if (entries == null) return false;
            foreach (var e in entries) if (e.RedDot) return true;
            return false;
        }
    }
}
