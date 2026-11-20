using System.Collections.Generic;
using System.Linq;
using Assets.Resources.Scripts.Quest.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    /// <summary>U1 Missions board rules (P1 spec §5.1–5.2, §5.4) against hand-built views and <see cref="FakeQuestBoard"/>.</summary>
    public class QuestBoardUiRulesTests
    {
        private static QuestCardView Card(string id, QuestLifecycle life, QuestCategory cat = QuestCategory.Main,
            string action = "", bool canTrack = true, bool tracked = false, bool isNew = false)
        {
            return new QuestCardView
            {
                Id = id, Category = cat, Lifecycle = life, IsNew = isNew, IsTracked = tracked,
                CanAccept = life == QuestLifecycle.Available, CanClaim = life == QuestLifecycle.Completable,
                CanTrack = canTrack, Action = new QuestAction { type = action, regionId = "r", encounterId = "e" },
                Pin = new QuestPin(), Progress = new List<QuestProgressLine>()
            };
        }

        private static QuestCategoryView View(QuestCategory c, bool visible, int completable, params QuestCardView[] cards) =>
            new QuestCategoryView { Category = c, Visible = visible, Completable = completable, Cards = cards.ToList(), Claimed = new List<QuestCardView>() };

        [Test]
        public void TabOrder_IsFixedFiveCategories()
        {
            CollectionAssert.AreEqual(
                new[] { QuestCategory.Main, QuestCategory.Production, QuestCategory.Gathering, QuestCategory.Exploration, QuestCategory.Npc },
                QuestBoardUiRules.TabOrder);
        }

        [Test]
        public void VisibleTabs_SkipHiddenCategories()
        {
            var tabs = QuestBoardUiRules.VisibleTabs(c => View(c, c != QuestCategory.Npc && c != QuestCategory.Production, 0));
            CollectionAssert.AreEqual(new[] { QuestCategory.Main, QuestCategory.Gathering, QuestCategory.Exploration }, tabs);
        }

        [Test]
        public void DefaultTab_RememberedThenFirstClaimableThenMain()
        {
            QuestCategoryView Get(QuestCategory c) => View(c, true, c == QuestCategory.Gathering || c == QuestCategory.Npc ? 1 : 0);
            Assert.AreEqual(QuestCategory.Exploration, QuestBoardUiRules.DefaultTab(Get, QuestCategory.Exploration));
            Assert.AreEqual(QuestCategory.Gathering, QuestBoardUiRules.DefaultTab(Get, null));
            Assert.AreEqual(QuestCategory.Main, QuestBoardUiRules.DefaultTab(c => View(c, true, 0), null));
            // Remembered tab that got hidden falls back.
            Assert.AreEqual(QuestCategory.Main,
                QuestBoardUiRules.DefaultTab(c => View(c, c != QuestCategory.Npc, 0), QuestCategory.Npc));
            // 主线 hidden and nothing to claim → first visible.
            Assert.AreEqual(QuestCategory.Production,
                QuestBoardUiRules.DefaultTab(c => View(c, c != QuestCategory.Main, 0), null));
        }

        [Test]
        public void Layout_SectionsAndAvailableCappedAtThree()
        {
            var view = View(QuestCategory.Gathering, true, 1,
                Card("c", QuestLifecycle.Completable), Card("a", QuestLifecycle.Active),
                Card("v1", QuestLifecycle.Available), Card("v2", QuestLifecycle.Available),
                Card("v3", QuestLifecycle.Available), Card("v4", QuestLifecycle.Available), Card("v5", QuestLifecycle.Available));
            view.Queued = 2;
            var layout = QuestBoardUiRules.Layout(view);
            CollectionAssert.AreEqual(new[] { "c" }, layout.Claimable.Select(x => x.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "a" }, layout.Active.Select(x => x.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "v1", "v2", "v3" }, layout.Available.Select(x => x.Id).ToArray());
            Assert.AreEqual(QuestBoardUiRules.MaxAvailableShown, layout.Available.Count);
            Assert.AreEqual(4, layout.QueuedHint, "board-queued 2 + 2 over the cap");
            Assert.IsFalse(layout.IsEmpty);
        }

        [Test]
        public void Layout_NoQueueHintWhenNothingWaits_AndRepeatablesStayOutOfCompleted()
        {
            var repeat = Card("rep", QuestLifecycle.Claimed);
            repeat.Repeatable = true;
            var view = View(QuestCategory.Npc, true, 0, Card("a", QuestLifecycle.Active));
            view.Claimed = new List<QuestCardView> { Card("done", QuestLifecycle.Claimed), repeat };
            var layout = QuestBoardUiRules.Layout(view);
            Assert.AreEqual(0, layout.QueuedHint);
            CollectionAssert.AreEqual(new[] { "done" }, layout.Claimed.Select(x => x.Id).ToArray());
            Assert.IsTrue(QuestBoardUiRules.Layout(View(QuestCategory.Npc, true, 0)).IsEmpty);
        }

        [Test]
        public void Primary_FollowsLifecycleAndActionType()
        {
            Assert.AreEqual(QuestPrimaryKind.Accept, QuestBoardUiRules.Primary(Card("x", QuestLifecycle.Available)));
            Assert.AreEqual(QuestPrimaryKind.Go, QuestBoardUiRules.Primary(Card("x", QuestLifecycle.Active)));
            Assert.AreEqual(QuestPrimaryKind.Sortie, QuestBoardUiRules.Primary(Card("x", QuestLifecycle.Active, action: "launchEncounter")));
            Assert.AreEqual(QuestPrimaryKind.StartPrologue, QuestBoardUiRules.Primary(Card("x", QuestLifecycle.Active, action: "startPrologue")));
            Assert.AreEqual(QuestPrimaryKind.Claim, QuestBoardUiRules.Primary(Card("x", QuestLifecycle.Completable)));
            var blocked = Card("x", QuestLifecycle.Completable);
            blocked.CanClaim = false;
            Assert.AreEqual(QuestPrimaryKind.ClaimBlocked, QuestBoardUiRules.Primary(blocked));
            Assert.AreEqual(QuestPrimaryKind.None, QuestBoardUiRules.Primary(Card("x", QuestLifecycle.Claimed)));
            Assert.AreEqual(QuestPrimaryKind.None, QuestBoardUiRules.Primary(null));
        }

        [Test]
        public void Primary_SortieNeedsEncounterIds()
        {
            var card = Card("x", QuestLifecycle.Active, action: "launchEncounter");
            card.Action.encounterId = "";
            Assert.AreEqual(QuestPrimaryKind.Go, QuestBoardUiRules.Primary(card));
        }

        [Test]
        public void Track_NeedsAcceptOnAvailable_TogglesOnLiveStates()
        {
            Assert.AreEqual(QuestTrackKind.NeedAccept, QuestBoardUiRules.Track(Card("x", QuestLifecycle.Available)));
            Assert.AreEqual(QuestTrackKind.Track, QuestBoardUiRules.Track(Card("x", QuestLifecycle.Active)));
            Assert.AreEqual(QuestTrackKind.Untrack, QuestBoardUiRules.Track(Card("x", QuestLifecycle.Completable, tracked: true)));
            Assert.AreEqual(QuestTrackKind.Hidden, QuestBoardUiRules.Track(Card("x", QuestLifecycle.Active, canTrack: false)));
            Assert.AreEqual(QuestTrackKind.Hidden, QuestBoardUiRules.Track(Card("x", QuestLifecycle.Claimed)));
        }

        [Test]
        public void NewBadge_RepeatRun_ProgressValues()
        {
            Assert.IsTrue(QuestBoardUiRules.ShowNewBadge(Card("x", QuestLifecycle.Available, isNew: true)));
            Assert.IsFalse(QuestBoardUiRules.ShowNewBadge(Card("x", QuestLifecycle.Claimed, isNew: true)));
            var rep = Card("x", QuestLifecycle.Completable);
            Assert.AreEqual(0, QuestBoardUiRules.RepeatRun(rep));
            rep.Repeatable = true;
            rep.ClaimCount = 2;
            Assert.AreEqual(3, QuestBoardUiRules.RepeatRun(rep));

            Assert.AreEqual(3, QuestBoardUiRules.ShownCurrent(new QuestProgressLine { Current = 7, Target = 3 }));
            Assert.AreEqual(2, QuestBoardUiRules.ShownCurrent(new QuestProgressLine { Current = 2, Target = 3 }));
            Assert.IsTrue(QuestBoardUiRules.LineDone(new QuestProgressLine { Current = 3, Target = 3 }));
            Assert.IsFalse(QuestBoardUiRules.LineDone(new QuestProgressLine { IsBool = true, Done = false }));

            var active = Card("x", QuestLifecycle.Active);
            active.Progress = new List<QuestProgressLine>
            {
                new QuestProgressLine { Current = 1, Target = 2 },
                new QuestProgressLine { IsBool = true, Done = true }
            };
            Assert.AreEqual(0.75f, QuestBoardUiRules.ProgressFill(active), 1e-4f);
            Assert.AreEqual(1f, QuestBoardUiRules.ProgressFill(Card("x", QuestLifecycle.Completable)));
            Assert.IsFalse(QuestBoardUiRules.ShowProgress(Card("x", QuestLifecycle.Available)));
            Assert.IsTrue(QuestBoardUiRules.ShowProgress(active));
        }

        [Test]
        public void FakeBoard_FiveCategoriesRedDotsAndQueue()
        {
            var board = new FakeQuestBoard();
            var tabs = QuestBoardUiRules.VisibleTabs(board.GetCategory);
            Assert.AreEqual(5, tabs.Count);
            Assert.AreEqual(QuestCategory.Main, QuestBoardUiRules.DefaultTab(board.GetCategory, null), "Main has a claimable");

            var gathering = QuestBoardUiRules.Layout(board.GetCategory(QuestCategory.Gathering));
            Assert.AreEqual(1, gathering.Claimable.Count);
            Assert.AreEqual(4, gathering.QueuedHint);
            Assert.LessOrEqual(gathering.Available.Count, QuestBoardUiRules.MaxAvailableShown);

            Assert.IsTrue(board.GetCategory(QuestCategory.Production).RedDot, "unseen P-01");
            board.MarkCategorySeen(QuestCategory.Production);
            Assert.IsFalse(board.GetCategory(QuestCategory.Production).RedDot, "entering the tab clears unseen");
            board.MarkCategorySeen(QuestCategory.Main);
            Assert.IsTrue(board.GetCategory(QuestCategory.Main).RedDot, "unclaimed Completable keeps the dot");
        }

        [Test]
        public void FakeBoard_AcceptTurnsAvailableIntoSortie_ClaimMovesToCompleted()
        {
            var board = new FakeQuestBoard();
            int changed = 0;
            board.Changed += () => changed++;
            var e01 = board.GetCategory(QuestCategory.Exploration).Cards.Single(c => c.Id == "fake_e01");
            Assert.AreEqual(QuestPrimaryKind.Accept, QuestBoardUiRules.Primary(e01));
            Assert.AreEqual(QuestTrackKind.NeedAccept, QuestBoardUiRules.Track(e01));
            Assert.IsTrue(board.TryAccept("fake_e01").Success);
            e01 = board.GetCategory(QuestCategory.Exploration).Cards.Single(c => c.Id == "fake_e01");
            Assert.AreEqual(QuestPrimaryKind.Sortie, QuestBoardUiRules.Primary(e01), "launchEncounter goes straight to battle");

            Assert.IsTrue(board.TryClaim("fake_m02").Success);
            var main = QuestBoardUiRules.Layout(board.GetCategory(QuestCategory.Main));
            Assert.AreEqual(0, main.Claimable.Count);
            Assert.IsTrue(main.Claimed.Any(c => c.Id == "fake_m02"));
            Assert.GreaterOrEqual(changed, 2);
        }

        [Test]
        public void FakeBoard_RepeatableClaimResetsInPlaceWithNextRun()
        {
            var board = new FakeQuestBoard();
            var g01 = board.GetCategory(QuestCategory.Gathering).Cards.Single(c => c.Id == "fake_g01");
            Assert.AreEqual(3, QuestBoardUiRules.RepeatRun(g01));
            Assert.IsTrue(board.TryClaim("fake_g01").Success);
            var layout = QuestBoardUiRules.Layout(board.GetCategory(QuestCategory.Gathering));
            var again = layout.Available.Single(c => c.Id == "fake_g01");
            Assert.AreEqual(4, QuestBoardUiRules.RepeatRun(again));
            Assert.IsFalse(layout.Claimed.Any(c => c.Id == "fake_g01"));
        }

        [Test]
        public void FakeBoard_TrackCapIsThree_FullMessageDetected()
        {
            var board = new FakeQuestBoard();
            Assert.AreEqual(2, board.GetTracked().Count);
            Assert.IsTrue(board.SetTracked("fake_n01", true).Success);
            var full = board.SetTracked("fake_m02", true);
            Assert.IsFalse(full.Success);
            Assert.IsTrue(QuestBoardUiRules.IsTrackFull(full));
            Assert.IsFalse(QuestBoardUiRules.IsTrackFull(QuestCommandResult.Fail("other")));
            Assert.AreEqual(3, board.GetTracked().Count);
        }
    }
}
