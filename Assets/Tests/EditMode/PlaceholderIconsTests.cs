using System.Linq;
using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace Assets.Tests.EditMode
{
    public class PlaceholderIconsTests
    {
        [Test]
        public void CanonicalResourceKey_MapsLegacyIcons()
        {
            Assert.AreEqual("res_scrap", PlaceholderIconRules.CanonicalResourceKey("Steel"));
            Assert.AreEqual("res_iron", PlaceholderIconRules.CanonicalResourceKey("SteelBar"));
            Assert.AreEqual("res_ingot", PlaceholderIconRules.CanonicalResourceKey("GoldBar"));
            Assert.AreEqual("res_alloy", PlaceholderIconRules.CanonicalResourceKey("Copper"));
            Assert.AreEqual("res_biofiber", PlaceholderIconRules.CanonicalResourceKey("Wood"));
            Assert.AreEqual("res_ration", PlaceholderIconRules.CanonicalResourceKey("Water"));
            Assert.AreEqual("res_crystal", PlaceholderIconRules.CanonicalResourceKey("Crystal"));
            Assert.AreEqual("res_organic", PlaceholderIconRules.CanonicalResourceKey("Organic"));
            Assert.AreEqual("fac_reactor", PlaceholderIconRules.CanonicalResourceKey("Reactor"));
            Assert.AreEqual("fac_synth", PlaceholderIconRules.CanonicalResourceKey("Synth"));
            Assert.AreEqual("item_generic", PlaceholderIconRules.CanonicalResourceKey(null));
        }

        [Test]
        public void TierAndQuestKeys_AreStable()
        {
            Assert.AreEqual("tier_S", PlaceholderIconRules.TierBadgeKey("S"));
            Assert.AreEqual("tier_SS", PlaceholderIconRules.TierBadgeKey("ss"));
            Assert.AreEqual("quest_story", PlaceholderIconRules.QuestTypeKey("Story"));
            Assert.AreEqual("quest_loop", PlaceholderIconRules.QuestTypeKey("Loop"));
        }

        [Test]
        public void StandardSize_Is64()
        {
            Assert.AreEqual(64, PlaceholderIconRules.StandardSize);
        }

        [Test]
        public void ItemCatalog_HasNoSharedIcons()
        {
            var report = ItemIconShareRules.Analyze();
            Assert.IsTrue(report.Ok, report.ToMarkdown());
            var allowedDuplicateItems = ItemCatalog.All.Values
                .GroupBy(def => PlaceholderIconRules.CanonicalResourceKey(def.icon))
                .Where(group => group.Count() > 1 && ItemIconShareRules.AllowedSharedIcons.Contains(group.Key))
                .Sum(group => group.Count() - 1);
            Assert.AreEqual(ItemCatalog.All.Count - allowedDuplicateItems, report.UniqueIconCount);
        }
    }
}
