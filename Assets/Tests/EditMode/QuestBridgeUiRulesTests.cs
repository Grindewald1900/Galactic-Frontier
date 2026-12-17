using System.Collections.Generic;
using System.Linq;
using Assets.Resources.Scripts.Quest.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    /// <summary>U3 Bridge entries + red dots + 当前主线 (P1 spec §5.5).</summary>
    public class QuestBridgeUiRulesTests
    {
        [Test]
        public void Entries_FiveInTabOrder_WithClaimableCountsAndDots()
        {
            var board = new FakeQuestBoard();
            var entries = QuestBridgeUiRules.Entries(board.GetCategory);
            CollectionAssert.AreEqual(QuestBoardUiRules.TabOrder, entries.Select(e => e.Category).ToArray());
            var main = entries[0];
            Assert.AreEqual(1, main.Claimable);
            Assert.IsTrue(main.ShowClaimable);
            Assert.IsTrue(main.RedDot);
            var npc = entries.Single(e => e.Category == QuestCategory.Npc);
            Assert.AreEqual(0, npc.Claimable);
            Assert.IsFalse(npc.ShowClaimable);
            Assert.IsFalse(npc.RedDot);
            Assert.IsTrue(QuestBridgeUiRules.AnyRedDot(entries));
        }

        [Test]
        public void Entries_KeepHiddenCategoriesAsLocked()
        {
            var entries = QuestBridgeUiRules.Entries(c => new QuestCategoryView { Category = c, Visible = c == QuestCategory.Main });
            Assert.AreEqual(5, entries.Count);
            Assert.IsFalse(entries[0].Locked);
            Assert.IsTrue(entries[1].Locked);
            Assert.IsFalse(QuestBridgeUiRules.AnyRedDot(entries));
            Assert.AreEqual(0, QuestBridgeUiRules.Entries(null).Count);
        }

        [Test]
        public void Headline_OnlyLiveMainQuests()
        {
            var board = new FakeQuestBoard();
            var head = board.GetMainHeadline();
            Assert.IsTrue(QuestBridgeUiRules.ShowHeadline(head));
            Assert.IsFalse(QuestBridgeUiRules.ShowHeadline(new QuestCardView { Category = QuestCategory.Npc, Lifecycle = QuestLifecycle.Active }));
            Assert.IsFalse(QuestBridgeUiRules.ShowHeadline(new QuestCardView { Category = QuestCategory.Main, Lifecycle = QuestLifecycle.Claimed }));
            Assert.IsFalse(QuestBridgeUiRules.ShowHeadline(null));
        }

        [Test]
        public void RedDots_ClearWhenSeenButStayForClaimable()
        {
            var board = new FakeQuestBoard();
            foreach (var c in QuestBoardUiRules.TabOrder) board.MarkCategorySeen(c);
            var entries = QuestBridgeUiRules.Entries(board.GetCategory);
            CollectionAssert.AreEqual(
                new[] { QuestCategory.Main, QuestCategory.Gathering },
                entries.Where(e => e.RedDot).Select(e => e.Category).ToArray());
        }
    }
}
