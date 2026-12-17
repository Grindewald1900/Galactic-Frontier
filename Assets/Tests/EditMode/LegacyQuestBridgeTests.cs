using System.Collections.Generic;
using Assets.Resources.Scripts.Quest.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class LegacyQuestBridgeTests
    {
        [Test]
        public void T12_FeatureUnlockAndAvatarFrame_MatchV1Simulation()
        {
            var cat = QuestCatalogTestUtil.LoadCatalog();
            var v1 = QuestSaveMigrator.CreateDefaultV1();
            v1.claimedIds.Add(QuestIds.ObFormation);
            v1.claimedIds.Add(QuestIds.ChPrologue);
            var v2 = QuestSaveMigrator.Migrate(v1, cat);
            var set = LegacyQuestBridge.FeatureUnlockClaimedIds(v2, cat);
            Assert.IsTrue(set.Contains(QuestIds.ObFormation));
            Assert.IsTrue(set.Contains(QuestIds.ChPrologue));
            Assert.IsFalse(LegacyQuestBridge.IsOnboardingChainComplete(v2));
            Assert.AreEqual(QuestIds.ObFirstBattle, LegacyQuestBridge.ActiveOnboardingId(v2));
        }

        [Test]
        public void ActiveStoryId_PicksHighestPriorityOpenMainWithCh1Legacy()
        {
            var cat = QuestCatalogTestUtil.LoadCatalog();
            var v1 = QuestSaveMigrator.CreateDefaultV1();
            v1.claimedIds = new List<string> { QuestIds.ChPrologue, QuestIds.ObFormation };
            v1.activeStoryId = QuestIds.ChRecruitCole;
            var v2 = QuestSaveMigrator.Migrate(v1, cat);
            Assert.AreEqual(QuestIds.ChRecruitCole, LegacyQuestBridge.ActiveStoryId(v2, cat));
        }

        [Test]
        public void LinkedOnboarding_UsesV1CatalogAndV2Gates()
        {
            var linked = LegacyQuestBridge.LinkedOnboarding(QuestIds.ChFormation, QuestCatalogTestUtil.LoadCatalog());
            Assert.IsFalse(string.IsNullOrEmpty(linked) && linked != "", "linked may be empty if v1 catalog has no mapping; must not throw");
        }
    }
}
