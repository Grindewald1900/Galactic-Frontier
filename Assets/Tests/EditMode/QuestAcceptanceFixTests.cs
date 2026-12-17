using System;
using System.Collections.Generic;
using System.IO;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Quest.Domain.Ui;
using Assets.Resources.Scripts.World.Domain;
using NUnit.Framework;
using UnityEngine;

namespace GalacticFrontier.Tests.EditMode
{
    public class QuestAcceptanceFixTests
    {
        [Test]
        public void ClaimFeedback_SuccessBuildsRewardPopupModel()
        {
            var card = new QuestCardView
            {
                Rewards = new List<QuestRewardV2>
                {
                    new QuestRewardV2 { kind = "credits", credits = 120 },
                    new QuestRewardV2 { kind = "item", itemDefId = "mat_scrap", quantity = 3, quality = 2 },
                    new QuestRewardV2 { kind = "xp", quantity = 25 }
                }
            };

            var feedback = QuestClaimFeedbackRules.Build(QuestCommandResult.Ok(), card);

            Assert.IsTrue(feedback.ShowRewardPopup);
            Assert.AreEqual(3, feedback.RewardLines.Count);
            Assert.AreEqual(QuestRewardIconKind.Credits, feedback.RewardLines[0].Kind);
            Assert.AreEqual(120, feedback.RewardLines[0].Quantity);
            Assert.AreEqual("mat_scrap", feedback.RewardLines[1].ItemDefId);
            Assert.AreEqual(2, feedback.RewardLines[1].Quality);
            Assert.AreEqual(QuestRewardIconKind.Xp, feedback.RewardLines[2].Kind);
        }

        [Test]
        public void ClaimFeedback_FailureFallsBackToSnackbar()
        {
            var feedback = QuestClaimFeedbackRules.Build(
                QuestCommandResult.Fail("Missing turn-in items."),
                new QuestCardView { Rewards = new List<QuestRewardV2> { new QuestRewardV2 { kind = "credits", credits = 1 } } });

            Assert.IsFalse(feedback.ShowRewardPopup);
            Assert.AreEqual("Missing turn-in items.", feedback.SnackbarText);
            Assert.AreEqual(0, feedback.RewardLines.Count);
        }

        [Test]
        public void ClaimFeedback_AllUiPathsUseSharedHelper()
        {
            string root = ProjectRoot();
            foreach (var relative in new[]
            {
                "Assets/Resources/Scripts/UI/Nexus/Screens/MissionsScreen.cs",
                "Assets/Resources/Scripts/UI/Nexus/Screens/BridgeScreen.cs",
                "Assets/Resources/Scripts/UI/Nexus/QuestTrackerDrawer.cs"
            })
            {
                string path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
                Assert.IsTrue(File.Exists(path), path);
                string source = File.ReadAllText(path);
                Assert.IsTrue(source.Contains("QuestBoardUi.ShowClaimFeedback"), relative);
            }
        }

        [Test]
        public void M13_BorderAnchor_ObjectiveHasStarMapNode()
        {
            var catalog = QuestCatalogTestUtil.LoadCatalog();
            var m13 = catalog.quests.Find(q => q != null && q.id == "m13_static_sweep");

            Assert.IsNotNull(m13);
            Assert.AreEqual(5, m13.chapter);
            Assert.IsNotNull(m13.pinTarget);
            string bodyId = QuestTrackingRules.ResolveMapBodyId(m13.pinTarget);
            Assert.AreEqual("body_frontier_anchor", bodyId);
            Assert.IsNotNull(SectorMapCatalog.Get(bodyId));
            Assert.IsTrue(QuestMapNodeRules.ShouldGenerateNode(bodyId, false, true));
        }

        [Test]
        public void V2MapPinsResolveToGeneratedSectorNodes()
        {
            var catalog = QuestCatalogTestUtil.LoadCatalog();
            foreach (var quest in catalog.quests)
            {
                if (quest?.pinTarget == null || string.IsNullOrEmpty(quest.pinTarget.kind)) continue;
                string bodyId = QuestTrackingRules.ResolveMapBodyId(quest.pinTarget);
                Assert.IsFalse(string.IsNullOrEmpty(bodyId), quest.id);
                Assert.IsNotNull(SectorMapCatalog.Get(bodyId), quest.id + " -> " + bodyId);
            }
        }

        private static string ProjectRoot()
        {
            string cwd = Directory.GetCurrentDirectory();
            if (File.Exists(Path.Combine(cwd, "Assets", "Resources", "Data", "Quests.json")))
                return cwd;
            if (!string.IsNullOrEmpty(Application.dataPath))
            {
                var data = new DirectoryInfo(Application.dataPath);
                if (data.Parent != null) return data.Parent.FullName;
            }
            throw new DirectoryNotFoundException("Galactic Frontier project root not found.");
        }
    }
}
