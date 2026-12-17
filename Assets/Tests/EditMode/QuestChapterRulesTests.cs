using System.Collections.Generic;
using Assets.Resources.Scripts.Quest.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class QuestChapterRulesTests
    {
        [Test]
        public void Ch5To6Story_LandsOnChapterFiveAndSixPages()
        {
            var ch5 = new[] { QuestIds.ChLineTier, QuestIds.ChStaticClear, QuestIds.ChModulePush, QuestIds.ChRationPrep };
            var ch6 = new[] { QuestIds.ChRareStock, QuestIds.ChOverchargeClear, QuestIds.ChEchoScout, QuestIds.ChSecondSignal };
            foreach (var id in ch5)
                Assert.AreEqual(5, QuestChapterRules.ChapterOf(QuestCatalog.Get(id)), id);
            foreach (var id in ch6)
                Assert.AreEqual(6, QuestChapterRules.ChapterOf(QuestCatalog.Get(id)), id);
        }

        [Test]
        public void EarlyChapters_KeepTheirPages()
        {
            Assert.AreEqual(1, QuestChapterRules.ChapterOf(QuestCatalog.Get(QuestIds.ChPrologue)));
            Assert.AreEqual(1, QuestChapterRules.ChapterOf(QuestCatalog.Get(QuestIds.ChOuterCleanup)));
            Assert.AreEqual(2, QuestChapterRules.ChapterOf(QuestCatalog.Get(QuestIds.ChScanSignal)));
            Assert.AreEqual(3, QuestChapterRules.ChapterOf(QuestCatalog.Get(QuestIds.ChOpenTheLock)));
            Assert.AreEqual(4, QuestChapterRules.ChapterOf(QuestCatalog.Get(QuestIds.ChLineOnline)));
        }

        [Test]
        public void EveryStoryChapter_HasSteps_AndNoneIsUnscoped()
        {
            var all = AllStoryViews(QuestStatus.Locked);
            foreach (var view in all)
                Assert.GreaterOrEqual(view.Def.chapterGroup, 1, view.Def.questId);
            for (int ch = 1; ch <= 6; ch++)
            {
                QuestChapterRules.Progress(all, ch, out _, out int total);
                Assert.GreaterOrEqual(total, 3, "chapter " + ch);
            }
        }

        [Test]
        public void ChapterPages_PartitionStoryList_WithoutOverlap()
        {
            var all = AllStoryViews(QuestStatus.Claimed);
            int sum = 0;
            foreach (int ch in QuestChapterRules.VisibleChapters(all))
                sum += QuestChapterRules.InChapter(all, ch).Count;
            Assert.AreEqual(all.Count, sum);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6 }, QuestChapterRules.VisibleChapters(all));
        }

        [Test]
        public void Midgame_CurrentQuestChapter_IsSelectedByDefault()
        {
            var all = AllStoryViews(QuestStatus.Claimed);
            SetStatus(all, QuestIds.ChSecondSignal, QuestStatus.Active);
            int current = QuestChapterRules.CurrentChapter(all);
            Assert.AreEqual(6, current);
            var page = QuestChapterRules.InChapter(all, current);
            Assert.AreEqual(4, page.Count);
            foreach (var view in page)
                StringAssert.StartsWith("ch6_", view.Def.questId);
            foreach (var view in QuestChapterRules.InChapter(all, 1))
                StringAssert.DoesNotStartWith("ch5_", view.Def.questId);
        }

        [Test]
        public void Prologue_OnlyChapterOneVisible()
        {
            var all = AllStoryViews(QuestStatus.Locked);
            SetStatus(all, QuestIds.ChPrologue, QuestStatus.Active);
            CollectionAssert.AreEqual(new[] { 1 }, QuestChapterRules.VisibleChapters(all));
            Assert.AreEqual(1, QuestChapterRules.CurrentChapter(all));
        }

        [Test]
        public void ResolveSelected_FallsBackToCurrent_WhenChapterNotVisible()
        {
            var visible = new List<int> { 1, 2 };
            Assert.AreEqual(2, QuestChapterRules.ResolveSelected(0, visible, 2));
            Assert.AreEqual(1, QuestChapterRules.ResolveSelected(1, visible, 2));
            Assert.AreEqual(2, QuestChapterRules.ResolveSelected(5, visible, 2));
        }

        [Test]
        public void ReadyStep_InEarlierChapter_WinsDefaultSelection()
        {
            var all = AllStoryViews(QuestStatus.Claimed);
            SetStatus(all, QuestIds.ChRationPrep, QuestStatus.Ready);
            SetStatus(all, QuestIds.ChRareStock, QuestStatus.Locked);
            Assert.AreEqual(5, QuestChapterRules.CurrentChapter(all));
        }

        private static List<QuestView> AllStoryViews(QuestStatus status)
        {
            var list = new List<QuestView>();
            foreach (var def in QuestCatalog.OfType(QuestType.Story))
                list.Add(new QuestView { Def = def, Status = status, CanClaim = status == QuestStatus.Ready });
            return list;
        }

        private static void SetStatus(List<QuestView> views, string questId, QuestStatus status)
        {
            var view = views.Find(v => v.Def.questId == questId);
            Assert.IsNotNull(view, questId);
            view.Status = status;
            view.CanClaim = status == QuestStatus.Ready;
        }
    }
}
