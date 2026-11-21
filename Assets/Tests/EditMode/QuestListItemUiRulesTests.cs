using System.Collections.Generic;
using Assets.Resources.Scripts.Quest.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class QuestListItemUiRulesTests
    {
        [Test]
        public void ToggleExpanded_AddsThenRemovesIndependently()
        {
            var set = new HashSet<string>();
            Assert.IsTrue(QuestListItemUiRules.ToggleExpanded(set, "q1"));
            Assert.IsTrue(QuestListItemUiRules.IsExpanded(set, "q1"));
            Assert.IsTrue(QuestListItemUiRules.ToggleExpanded(set, "q2"));
            Assert.IsTrue(QuestListItemUiRules.IsExpanded(set, "q1"));
            Assert.IsTrue(QuestListItemUiRules.IsExpanded(set, "q2"));
            Assert.IsFalse(QuestListItemUiRules.ToggleExpanded(set, "q1"));
            Assert.IsFalse(QuestListItemUiRules.IsExpanded(set, "q1"));
            Assert.IsTrue(QuestListItemUiRules.IsExpanded(set, "q2"));
        }

        [Test]
        public void ToggleExpanded_NullOrEmpty_IsNoOp()
        {
            Assert.IsFalse(QuestListItemUiRules.ToggleExpanded(null, "q1"));
            var set = new HashSet<string>();
            Assert.IsFalse(QuestListItemUiRules.ToggleExpanded(set, null));
            Assert.IsFalse(QuestListItemUiRules.ToggleExpanded(set, ""));
            Assert.AreEqual(0, set.Count);
        }

        [Test]
        public void ExpandChevronZDegrees_CollapsedDownExpandedUp()
        {
            Assert.AreEqual(-90f, QuestListItemUiRules.ExpandChevronZDegrees(false));
            Assert.AreEqual(90f, QuestListItemUiRules.ExpandChevronZDegrees(true));
        }
    }
}
