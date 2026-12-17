using System.Collections.Generic;
using Assets.Resources.Scripts.Quest.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    /// <summary>U2 tracker drawer + star-map pin rules (P1 spec §5.3).</summary>
    public class QuestTrackerUiRulesTests
    {
        private static QuestCardView Card(string id, QuestLifecycle life, string pinKind = "", string pinId = "", bool onMap = true) =>
            new QuestCardView
            {
                Id = id, Lifecycle = life, CanClaim = life == QuestLifecycle.Completable,
                Action = new QuestAction(), Pin = new QuestPin { kind = pinKind, id = pinId }, PinOnMap = onMap
            };

        [Test]
        public void Rows_AtMostThree_DropClaimed()
        {
            var rows = QuestTrackerUiRules.Rows(new List<QuestCardView>
            {
                Card("a", QuestLifecycle.Active), Card("gone", QuestLifecycle.Claimed), null,
                Card("b", QuestLifecycle.Completable), Card("c", QuestLifecycle.Active), Card("d", QuestLifecycle.Active)
            });
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("a", rows[0].Id);
            Assert.AreEqual("c", rows[2].Id);
            Assert.AreEqual(0, QuestTrackerUiRules.Rows(null).Count);
        }

        [Test]
        public void RowAction_ClaimWhenCompletable_GoWhenActive()
        {
            Assert.AreEqual(QuestPrimaryKind.Claim, QuestTrackerUiRules.RowAction(Card("x", QuestLifecycle.Completable)));
            Assert.AreEqual(QuestPrimaryKind.Go, QuestTrackerUiRules.RowAction(Card("x", QuestLifecycle.Active)));
        }

        [Test]
        public void Pins_BodyPoiDirect_RegionResolved_OffMapSkipped_Distinct()
        {
            var tracked = new List<QuestCardView>
            {
                Card("a", QuestLifecycle.Active, "body", "body_outer_haven"),
                Card("b", QuestLifecycle.Active, "region", "sec01_frontier_boss"),
                Card("c", QuestLifecycle.Completable, "body", "body_outer_haven")
            };
            var ids = QuestTrackerUiRules.PinBodyIds(tracked, r => r == "sec01_frontier_boss" ? "body_frontier_anchor" : null);
            CollectionAssert.AreEqual(new[] { "body_outer_haven", "body_frontier_anchor" }, ids);

            var poi = Card("p", QuestLifecycle.Active, "poi", "poi_scrap_belt");
            Assert.AreEqual("poi_scrap_belt", QuestTrackerUiRules.PinBodyId(poi, null));

            var off = Card("o", QuestLifecycle.Active, "body", "body_abyss", onMap: false);
            Assert.IsNull(QuestTrackerUiRules.PinBodyId(off, null));
            Assert.IsTrue(QuestTrackerUiRules.ShowOffMapHint(off));
            Assert.IsFalse(QuestTrackerUiRules.ShowOffMapHint(Card("n", QuestLifecycle.Active)), "no pin → no hint");
        }

        [Test]
        public void FakeBoard_TrackedRowsAndUntrackAfterClaim()
        {
            var board = new FakeQuestBoard();
            var rows = QuestTrackerUiRules.Rows(board.GetTracked());
            CollectionAssert.AreEqual(new[] { "fake_m01", "fake_g01" }, rows.ConvertAll(r => r.Id).ToArray());
            Assert.AreEqual(QuestPrimaryKind.StartPrologue, QuestTrackerUiRules.RowAction(rows[0]));
            Assert.AreEqual(QuestPrimaryKind.Claim, QuestTrackerUiRules.RowAction(rows[1]));
            CollectionAssert.AreEqual(new[] { "body_outer_haven" }, QuestTrackerUiRules.PinBodyIds(board.GetTracked(), null));

            Assert.IsTrue(board.SetTracked("fake_m01", false).Success);
            Assert.AreEqual(1, QuestTrackerUiRules.Rows(board.GetTracked()).Count);
        }
    }
}
