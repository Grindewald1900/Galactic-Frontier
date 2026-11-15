using Assets.Resources.Scripts.Quest.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class QuestCatalogValidatorTests
    {
        [Test]
        public void Validate_CatalogPasses()
        {
            var report = QuestCatalogValidator.Validate();
            Assert.IsTrue(report.Ok, report.ToMarkdown());
        }

        [Test]
        public void Story_ChaptersAreTagged_OneThroughSix()
        {
            Assert.AreEqual(1, QuestCatalog.Get(QuestIds.ChPrologue).chapterGroup);
            Assert.AreEqual(1, QuestCatalog.Get(QuestIds.ChOuterCleanup).chapterGroup);
            Assert.AreEqual(2, QuestCatalog.Get(QuestIds.ChIdleGather).chapterGroup);
            Assert.AreEqual(2, QuestCatalog.Get(QuestIds.ChHullLeak).chapterGroup);
            Assert.AreEqual(3, QuestCatalog.Get(QuestIds.ChTwoRoutes).chapterGroup);
            Assert.AreEqual(3, QuestCatalog.Get(QuestIds.ChOpenTheLock).chapterGroup);
            Assert.AreEqual(4, QuestCatalog.Get(QuestIds.ChSecondSpur).chapterGroup);
            Assert.AreEqual(4, QuestCatalog.Get(QuestIds.ChLineOnline).chapterGroup);
            Assert.AreEqual(5, QuestCatalog.Get(QuestIds.ChModulePush).chapterGroup);
            Assert.AreEqual(6, QuestCatalog.Get(QuestIds.ChSecondSignal).chapterGroup);
        }

        [Test]
        public void Story_HasTeachingIntent()
        {
            foreach (var def in QuestCatalog.OfType(QuestType.Story))
            {
                Assert.IsFalse(string.IsNullOrEmpty(def.teachingIntentEn), def.questId);
                Assert.IsFalse(string.IsNullOrEmpty(def.teachingIntentZh), def.questId);
            }
        }

        [Test]
        public void ChapterThree_PrepLinksStarportOnboarding()
        {
            var def = QuestCatalog.Get(QuestIds.ChExpeditionPrep);
            Assert.AreEqual(QuestIds.ObNpcShop, def.linkedOnboardingStepId);
        }

        [Test]
        public void OuterCleanup_SeedsRepairPartsForCraftLoop()
        {
            var def = QuestCatalog.Get(QuestIds.ChOuterCleanup);
            bool found = false;
            foreach (var r in def.rewards)
            {
                if (r != null && r.itemDefId == "mat_repair_parts" && r.quantity >= 3)
                    found = true;
            }

            Assert.IsTrue(found);
        }
    }
}
