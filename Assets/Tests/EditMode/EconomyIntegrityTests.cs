using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class EconomyIntegrityTests
    {
        [Test]
        public void Integrity_CatalogPasses()
        {
            var report = EconomyIntegrityValidator.Validate();
            Assert.IsTrue(report.Ok, report.ToMarkdown());
        }

        [Test]
        public void ResourceTiers_CoverLadder()
        {
            Assert.AreEqual(ResourceTier.Raw, ItemCatalog.Get("mat_iron_ore").resourceTier);
            Assert.AreEqual(ResourceTier.Refined, ItemCatalog.Get("mat_alloy_plate").resourceTier);
            Assert.AreEqual(ResourceTier.Refined, ItemCatalog.Get("int_refined_ingot").resourceTier);
            Assert.AreEqual(ResourceTier.Component, ItemCatalog.Get("int_armor_frame").resourceTier);
            Assert.AreEqual(ResourceTier.Gear, ItemCatalog.Get("con_repair_kit").resourceTier);
            Assert.AreEqual(ResourceTier.Gear, ItemCatalog.Get("eq_pulse_rifle").resourceTier);
        }

        [Test]
        public void OrphanConsumables_Removed()
        {
            Assert.IsNull(ItemCatalog.Get("con_stim"));
            Assert.IsNull(ItemCatalog.Get("con_nano_paste"));
        }

        [Test]
        public void AlloyAndParts_HaveCraftSources()
        {
            Assert.NotNull(RecipeCatalog.Get("rcp_stamp_alloy"));
            Assert.NotNull(RecipeCatalog.Get("rcp_salvage_parts"));
            Assert.NotNull(RecipeCatalog.Get("rcp_make_plasma_blade"));
        }

        [Test]
        public void ShopKit_CostsMoreThanCraftedPartsPath()
        {
            int shopKit = EconomyBudgetRules.ShopBuyPrice("con_repair_kit");
            int parts = EconomyBudgetRules.ShopBuyPrice("mat_repair_parts");
            int scrap = EconomyBudgetRules.ShopBuyPrice("mat_scrap");
            // Craft: 5 scrap + 1 parts (if bought) vs shop kit
            int craftBuyFloor = scrap * 5 + parts;
            Assert.Greater(shopKit, craftBuyFloor);
        }

        [Test]
        public void Simulator_ProducesHourlyCurve()
        {
            var report = EconomySimulator.Run(6);
            Assert.AreEqual(6, report.Samples.Count);
            Assert.IsTrue(report.Csv.Contains("iron_ore"));
            Assert.IsTrue(report.Markdown.Contains("Economy simulation"));
            Assert.Greater(report.Samples[5].IronOre, report.Samples[0].IronOre);
        }

        [Test]
        public void ChapterBudgets_CoverMidgame()
        {
            Assert.AreEqual(6, EconomyBudgetRules.ChapterBudgets().Count);
            Assert.Greater(EconomyBudgetRules.ChapterBudgets()[0].IronOrePerHour, 0f);
            Assert.Greater(EconomyBudgetRules.ChapterBudgets()[3].ScrapPerHour, EconomyBudgetRules.ChapterBudgets()[2].ScrapPerHour);
            Assert.Greater(EconomyBudgetRules.ChapterBudgets()[3].NavShardPerHour, 0f);
        }

        [Test]
        public void MidgameRules_NavShardTax_StartsAtModuleLevelFour()
        {
            Assert.AreEqual(0, MidgameEconomyRules.NavShardCostForModule(3));
            Assert.AreEqual(1, MidgameEconomyRules.NavShardCostForModule(4));
            Assert.AreEqual(2, MidgameEconomyRules.NavShardCostForModule(6));
            Assert.AreEqual(1, MidgameEconomyRules.NavShardCostForLineUpgrade(1));
            Assert.AreEqual(2, MidgameEconomyRules.NavShardCostForLineUpgrade(2));
            Assert.AreEqual(4, MidgameEconomyRules.ChapterForHour(8));
            Assert.AreEqual(6, MidgameEconomyRules.ChapterForHour(18));
        }

        [Test]
        public void Simulator_RunsThroughChapterSix()
        {
            var report = EconomySimulator.Run(18);
            Assert.AreEqual(18, report.Samples.Count);
            Assert.AreEqual(6, report.Samples[17].Chapter);
            Assert.IsTrue(report.Csv.Contains("nav_shards"));
            // Nav shards should not explode — sinks keep them bounded.
            Assert.Less(report.Samples[17].NavShards, 40);
        }
    }
}
