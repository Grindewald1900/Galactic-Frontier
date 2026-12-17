using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Quest.Domain
{
    /// <summary>
    /// Pure U2 rules (P1 spec §5.3): tracker drawer rows (≤3, player-picked, no primary goal), row button, the
    /// "target not on map" hint, and star-map marker ids resolved from <see cref="QuestCardView.Pin"/>.
    /// </summary>
    public static class QuestTrackerUiRules
    {
        public static int MaxRows => QuestTrackingRules.MaxTracked;

        public const string PinBody = "body";
        public const string PinPoi = "poi";
        public const string PinRegion = "region";

        /// <summary>Drawer rows in tracking order, at most 3; claimed / hidden leftovers are dropped.</summary>
        public static List<QuestCardView> Rows(IReadOnlyList<QuestCardView> tracked)
        {
            var rows = new List<QuestCardView>();
            if (tracked == null) return rows;
            foreach (var card in tracked)
            {
                if (card == null) continue;
                if (card.Lifecycle == QuestLifecycle.Claimed || card.Lifecycle == QuestLifecycle.Hidden) continue;
                rows.Add(card);
                if (rows.Count >= MaxRows) break;
            }
            return rows;
        }

        /// <summary>Row button: 领取 / 出击 / 开始序章 / 前往 — same kinds as the board card.</summary>
        public static QuestPrimaryKind RowAction(QuestCardView card) => QuestBoardUiRules.Primary(card);

        public static bool HasPin(QuestCardView card) =>
            card?.Pin != null && !string.IsNullOrEmpty(card.Pin.kind) && !string.IsNullOrEmpty(card.Pin.id);

        /// <summary>"目标未上图 · 先探测相邻节点" when the quest points somewhere the map does not show yet.</summary>
        public static bool ShowOffMapHint(QuestCardView card) => HasPin(card) && !card.PinOnMap;

        /// <summary>Map body id for one pin: body / poi use the id, region resolves through the sector map.</summary>
        public static string PinBodyId(QuestCardView card, Func<string, string> regionToBody)
        {
            if (!HasPin(card) || !card.PinOnMap) return null;
            switch (card.Pin.kind)
            {
                case PinBody:
                case PinPoi:
                    return card.Pin.id;
                case PinRegion:
                    return regionToBody?.Invoke(card.Pin.id);
                default:
                    return null;
            }
        }

        /// <summary>Distinct marker ids for the star map; one ◎ per node even when several tracked quests share it.</summary>
        public static List<string> PinBodyIds(IReadOnlyList<QuestCardView> tracked, Func<string, string> regionToBody)
        {
            var ids = new List<string>();
            foreach (var card in Rows(tracked))
            {
                var id = PinBodyId(card, regionToBody);
                if (!string.IsNullOrEmpty(id) && !ids.Contains(id)) ids.Add(id);
            }
            return ids;
        }
    }
}
