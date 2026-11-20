using NUnit.Framework;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Quest.Domain.Ui;

namespace GalacticFrontier.Tests.EditMode
{
    public sealed class QuestProgressTextTests
    {
        [Test]
        public void RealCatalogHasExpectedEnabledQuestCount()
        {
            var file = QuestCatalogTestUtil.LoadCatalog();
            int enabled = 0;
            foreach (var quest in file.quests)
                if (quest != null && quest.P1Status != QuestP1Status.Reserved) enabled++;
            Assert.AreEqual(70, enabled);
        }

        [Test]
        public void UnknownLabelUsesFallbackWithoutRawKey()
        {
            var line = new QuestProgressLine { Label = "unknown.rawKey", IsBool = true, Done = false };
            string text = QuestProgressText.Format(line, id => id == "ui.quest_board.fallback" ? "Complete the objective" : id,
                _ => { });
            Assert.IsFalse(text.Contains("unknown.rawKey"));
            Assert.IsFalse(text.Contains("ui."));
            Assert.AreEqual("Complete the objective", text);
        }

        [Test]
        public void NumericLinesNeverExposeConditionPrefixes()
        {
            var line = new QuestProgressLine { Label = "item.count", Current = 1, Target = 4 };
            string text = QuestProgressText.Format(line, id => id == "ui.quest_board.item" ? "Hold {0} ({1}/{2})" : id,
                _ => { });
            Assert.IsFalse(text.Contains("item."));
            Assert.IsFalse(text.Contains("ui."));
        }
    }
}
