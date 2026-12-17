using System;
using System.Collections.Generic;
using System.Linq;

namespace Assets.Resources.Scripts.Quest.Domain
{
    /// <summary>
    /// Deterministic in-memory <see cref="IQuestBoard"/> for UI preview (U1–U3).
    /// Repeatable claims return the card to Available; tracking is capped at 3.
    /// Category red-dot = any unseen (IsNew) card or any Completable card (§2.4).
    /// </summary>
    public sealed class FakeQuestBoard : IQuestBoard
    {
        public const int MaxTracked = 3;
        public const string TrackFullMessage = "Already tracking 3 quests. Untrack one first.";

        private sealed class Entry
        {
            public QuestCardView Card;
            public int Priority;
            public bool Queued;
        }

        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<string> tracked = new List<string>();

        public event Action Changed;

        public FakeQuestBoard()
        {
            Add("fake_m01", "M-01", QuestCategory.Main, QuestLifecycle.Active, 100, true, false, 1,
                "失控的返航", "抵达外缘港并确认编队。",
                new QuestProgressLine { Label = "Signal", Current = 1, Target = 1, IsBool = true, Done = true },
                "startPrologue", "", "", "body", "body_outer_haven", true);
            Add("fake_m02", "M-02", QuestCategory.Main, QuestLifecycle.Completable, 90, false, false, 0,
                "确认信标", "领取已清理信标的奖励。",
                new QuestProgressLine { Label = "Beacon", Current = 1, Target = 1, IsBool = true, Done = true },
                "", "", "", "body", "body_outer_haven", true);
            Add("fake_p01", "P-01", QuestCategory.Production, QuestLifecycle.Available, 80, true, false, 0,
                "开工产线", "建造一条生产线。",
                new QuestProgressLine { Label = "Lines", Current = 0, Target = 1 });
            Add("fake_g01", "G-01", QuestCategory.Gathering, QuestLifecycle.Completable, 70, false, true, 2,
                "外缘铁矿", "完成 3 个采集周期。",
                new QuestProgressLine { Label = "Gathered", Current = 3, Target = 3, Done = true },
                "", "", "", "body", "body_outer_haven", true);
            entries[entries.Count - 1].Card.TurnIn = new List<QuestTurnIn>
            {
                new QuestTurnIn { itemDefId = "mat_iron_ore", quantity = 3, minQuality = 1 }
            };
            Add("fake_e01", "E-01", QuestCategory.Exploration, QuestLifecycle.Available, 60, false, false, 0,
                "静电清扫", "清剿残存的静电场编队。",
                null, "launchEncounter", "sec01_frontier_boss", "enc_mid_static", "body", "body_frontier_anchor", true);
            Add("fake_n01", "N-01", QuestCategory.Npc, QuestLifecycle.Active, 50, false, false, 1,
                "星港购或售", "在星港商店完成一笔交易。",
                new QuestProgressLine { Label = "Trades", Current = 0, Target = 1 });
            Add("fake_n02", "N-02", QuestCategory.Npc, QuestLifecycle.Claimed, 40, false, false, 1,
                "旧识", "已完成的联系人委托。");
            for (int i = 0; i < 4; i++)
            {
                Add("fake_gq" + i, "G-Q" + (i + 1), QuestCategory.Gathering, QuestLifecycle.Available, 20 - i, false, false, 0,
                    "排队采集 " + (i + 1), "用于预览每类 3 条可见上限之外的队列。");
                entries[entries.Count - 1].Queued = true;
            }

            tracked.Add("fake_m01");
            tracked.Add("fake_g01");
            SyncTrackedFlags();
        }

        private void Add(
            string id, string displayId, QuestCategory cat, QuestLifecycle life, int priority,
            bool isNew, bool repeat, int claims, string title, string summary,
            QuestProgressLine progress = null, string action = "", string regionId = "", string encounterId = "",
            string pinKind = "", string pinId = "", bool pinOnMap = false)
        {
            var card = new QuestCardView
            {
                Id = id,
                DisplayId = displayId,
                Title = title,
                Summary = summary,
                Category = cat,
                Lifecycle = life,
                IsNew = isNew,
                Repeatable = repeat,
                ClaimCount = claims,
                CanAccept = life == QuestLifecycle.Available,
                CanClaim = life == QuestLifecycle.Completable,
                CanTrack = life == QuestLifecycle.Available || life == QuestLifecycle.Active || life == QuestLifecycle.Completable,
                Progress = progress == null ? (IReadOnlyList<QuestProgressLine>)new List<QuestProgressLine>() : new List<QuestProgressLine> { progress },
                Rewards = new List<QuestRewardV2>
                {
                    new QuestRewardV2 { kind = "credits", credits = 100 },
                    new QuestRewardV2 { kind = "item", itemDefId = "mat_scrap", quantity = 2, quality = 1 }
                },
                TurnIn = new List<QuestTurnIn>(),
                Action = new QuestAction { type = action, regionId = regionId, encounterId = encounterId },
                Pin = new QuestPin { kind = pinKind, id = pinId },
                PinOnMap = pinOnMap
            };
            entries.Add(new Entry { Card = card, Priority = priority });
        }

        public QuestCategoryView GetCategory(QuestCategory c)
        {
            var all = entries.Where(e => e.Card.Category == c).ToList();
            var visible = all
                .Where(e => e.Card.Lifecycle != QuestLifecycle.Hidden && e.Card.Lifecycle != QuestLifecycle.Claimed && !e.Queued)
                .OrderByDescending(e => e.Card.CanClaim)
                .ThenByDescending(e => e.Card.Lifecycle == QuestLifecycle.Active)
                .ThenByDescending(e => e.Priority)
                .Select(e => e.Card)
                .ToList();
            var claimed = all.Where(e => e.Card.Lifecycle == QuestLifecycle.Claimed).Select(e => e.Card).ToList();
            int queued = all.Count(e => e.Card.Lifecycle == QuestLifecycle.Available && e.Queued);
            return new QuestCategoryView
            {
                Category = c,
                Visible = true,
                RedDot = all.Any(e => e.Card.IsNew) || all.Any(e => e.Card.CanClaim),
                Completable = all.Count(e => e.Card.CanClaim),
                Queued = queued,
                Cards = visible,
                Claimed = claimed
            };
        }

        public IReadOnlyList<QuestCardView> GetTracked()
        {
            return tracked.Select(Find).Where(c => c != null).ToList();
        }

        public QuestCardView GetMainHeadline()
        {
            return entries
                .Where(e => e.Card.Category == QuestCategory.Main &&
                            (e.Card.Lifecycle == QuestLifecycle.Active ||
                             e.Card.Lifecycle == QuestLifecycle.Completable ||
                             e.Card.Lifecycle == QuestLifecycle.Available))
                .OrderByDescending(e => e.Priority)
                .Select(e => e.Card)
                .FirstOrDefault();
        }

        public QuestCommandResult TryAccept(string id)
        {
            var c = Find(id);
            if (c == null || c.Lifecycle != QuestLifecycle.Available)
                return QuestCommandResult.Fail("Quest is not available.");
            c.Lifecycle = QuestLifecycle.Active;
            c.CanAccept = false;
            c.CanTrack = true;
            Changed?.Invoke();
            return QuestCommandResult.Ok();
        }

        public QuestCommandResult TryClaim(string id)
        {
            var c = Find(id);
            if (c == null || c.Lifecycle != QuestLifecycle.Completable)
                return QuestCommandResult.Fail("Quest is not completable.");
            c.ClaimCount++;
            if (c.Repeatable)
            {
                c.Lifecycle = QuestLifecycle.Available;
                c.CanClaim = false;
                c.CanAccept = true;
                c.CanTrack = true;
            }
            else
            {
                c.Lifecycle = QuestLifecycle.Claimed;
                c.CanClaim = false;
                c.CanAccept = false;
                c.CanTrack = false;
                tracked.Remove(id);
            }
            SyncTrackedFlags();
            Changed?.Invoke();
            return QuestCommandResult.Ok();
        }

        public QuestCommandResult SetTracked(string id, bool on)
        {
            var c = Find(id);
            if (c == null || !c.CanTrack)
                return QuestCommandResult.Fail("Quest cannot be tracked.");
            if (on)
            {
                if (tracked.Contains(id))
                    return QuestCommandResult.Ok();
                if (tracked.Count >= MaxTracked)
                    return QuestCommandResult.Fail(TrackFullMessage);
                tracked.Add(id);
            }
            else if (!tracked.Remove(id))
            {
                return QuestCommandResult.Ok();
            }
            SyncTrackedFlags();
            Changed?.Invoke();
            return QuestCommandResult.Ok();
        }

        public void MarkCategorySeen(QuestCategory c)
        {
            bool changed = false;
            foreach (var e in entries.Where(e => e.Card.Category == c))
            {
                if (e.Card.IsNew)
                {
                    e.Card.IsNew = false;
                    changed = true;
                }
            }
            if (changed)
                Changed?.Invoke();
        }

        public void RefreshAll()
        {
            SyncTrackedFlags();
        }

        private void SyncTrackedFlags()
        {
            var set = new HashSet<string>(tracked);
            foreach (var e in entries)
                e.Card.IsTracked = set.Contains(e.Card.Id);
        }

        private QuestCardView Find(string id)
        {
            return entries.Select(e => e.Card).FirstOrDefault(c => c.Id == id);
        }
    }
}
