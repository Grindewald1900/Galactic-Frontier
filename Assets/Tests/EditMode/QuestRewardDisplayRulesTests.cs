using System.Collections.Generic;
using Assets.Resources.Scripts.Quest.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class QuestRewardDisplayRulesTests
    {
        [Test]
        public void Map_Item_UsesDefIdAndQuantity()
        {
            var chip = QuestRewardDisplayRules.Map(new QuestRewardV2 { kind = "item", itemDefId = "ore_iron", quantity = 3 });
            Assert.AreEqual(QuestRewardIconKind.Item, chip.Kind);
            Assert.AreEqual("ore_iron", chip.ItemDefId);
            Assert.AreEqual(3, chip.Count);
            Assert.AreEqual("×3", chip.CountText);
        }

        [Test]
        public void Map_Credits_UsesCreditsPlaceholder()
        {
            var chip = QuestRewardDisplayRules.Map(new QuestRewardV2 { kind = "credits", credits = 150 });
            Assert.AreEqual(QuestRewardIconKind.Credits, chip.Kind);
            Assert.AreEqual(QuestRewardDisplayRules.CreditsIconKey, chip.IconKey);
            Assert.AreEqual("×150", chip.CountText);

            var implicitCredits = QuestRewardDisplayRules.Map(new QuestRewardV2 { credits = 40 });
            Assert.AreEqual(QuestRewardIconKind.Credits, implicitCredits.Kind);
        }

        [Test]
        public void Map_ZeroCredits_IsHidden()
        {
            Assert.IsNull(QuestRewardDisplayRules.Map(new QuestRewardV2 { kind = "credits", credits = 0 }));
            Assert.IsNull(QuestRewardDisplayRules.Map(null));
        }

        [Test]
        public void Map_XpAndUnknown_UsePlaceholders()
        {
            var xp = QuestRewardDisplayRules.Map(new QuestRewardV2 { kind = "xp", quantity = 25 });
            Assert.AreEqual(QuestRewardIconKind.Xp, xp.Kind);
            Assert.AreEqual(QuestRewardDisplayRules.XpIconKey, xp.IconKey);
            Assert.AreEqual("×25", xp.CountText);

            var unknown = QuestRewardDisplayRules.Map(new QuestRewardV2 { kind = "body", quantity = 0 });
            Assert.AreEqual(QuestRewardIconKind.Unknown, unknown.Kind);
            Assert.AreEqual(QuestRewardDisplayRules.UnknownIconKey, unknown.IconKey);
            Assert.AreEqual("×1", unknown.CountText);

            var itemWithoutId = QuestRewardDisplayRules.Map(new QuestRewardV2 { kind = "item", quantity = 2 });
            Assert.AreEqual(QuestRewardIconKind.Unknown, itemWithoutId.Kind);
        }

        [Test]
        public void Build_SkipsHiddenAndCaps()
        {
            var rewards = new List<QuestRewardV2>
            {
                new QuestRewardV2 { kind = "credits", credits = 0 },
                new QuestRewardV2 { kind = "item", itemDefId = "a", quantity = 1 },
                null,
                new QuestRewardV2 { kind = "item", itemDefId = "b", quantity = 2 },
                new QuestRewardV2 { kind = "credits", credits = 10 }
            };
            var chips = QuestRewardDisplayRules.Build(rewards, 2);
            Assert.AreEqual(2, chips.Count);
            Assert.AreEqual("a", chips[0].ItemDefId);
            Assert.AreEqual("b", chips[1].ItemDefId);
            Assert.AreEqual(0, QuestRewardDisplayRules.Build(null).Count);
        }

        [Test]
        public void TrackFailureText_FullUsesLocalizedText()
        {
            var full = QuestCommandResult.Fail(QuestTrackingRules.TrackFullMessage);
            Assert.AreEqual("最多追踪", QuestBoardUiRules.TrackFailureText(full, "最多追踪"));
            var fake = new FakeQuestBoard().SetTracked("missing", true);
            Assert.AreEqual(fake.Message, QuestBoardUiRules.TrackFailureText(fake, "最多追踪"));
            Assert.AreEqual("", QuestBoardUiRules.TrackFailureText(QuestCommandResult.Ok(), "最多追踪"));
        }

        [Test]
        public void TrackFailureText_FakeBoardFullMessage_IsDetected()
        {
            var full = QuestCommandResult.Fail(FakeQuestBoard.TrackFullMessage);
            Assert.AreEqual("FULL", QuestBoardUiRules.TrackFailureText(full, "FULL"));
        }
    }
}
