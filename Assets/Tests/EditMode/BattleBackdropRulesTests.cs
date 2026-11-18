using System.Collections.Generic;
using Assets.Resources.Scripts.World.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class BattleBackdropRulesTests
    {
        static List<BattleBackdropEntry> Regions() => BattleBackdropRules.DefaultRegionEntries();

        [Test]
        public void DefaultEntries_CoverSixRegions_WithBattlePaths()
        {
            var regions = Regions();
            Assert.AreEqual(6, regions.Count);
            CollectionAssert.AreEquivalent(
                new[] { "outer", "mining", "convoy", "rift", "abyss", "anchor" },
                regions.ConvertAll(r => r.Key));
            foreach (var r in regions)
            {
                Assert.AreEqual("Images/Backgrounds/Battle/bg_battle_" + r.Key, r.ResourcePath);
                if (r.Key == "anchor")
                    Assert.AreEqual(0.30f, r.DimOverride.Value, 1e-5f, "Anchor ships at 30% dim.");
                else
                    Assert.IsNull(r.DimOverride, "Other regions follow the player's dim.");
                Assert.AreEqual(0f, r.TintA);
            }
        }

        [TestCase("enc_outer_main", "", "outer")]
        [TestCase("enc_outer_boss", "", "outer")]
        [TestCase("enc_mining_s5", "", "mining")]
        [TestCase("enc_mid_static", "", "anchor")]
        [TestCase("", "sec01_mining_spur", "mining")]
        [TestCase("", "sec01_frontier_boss", "anchor")]
        [TestCase("", "", "outer")]
        public void RegionKey_ReusesRegionBackgroundRules(string encounter, string region, string expected)
        {
            Assert.AreEqual(expected, BattleBackdropRules.RegionKeyFor(encounter, region));
        }

        [Test]
        public void Resolve_RegionArtWhenPresent()
        {
            var r = BattleBackdropRules.Resolve(Regions(), null, "enc_outer_main", "", false, p => true);
            Assert.AreEqual(BattleBackdropSource.Region, r.Source);
            Assert.AreEqual("Images/Backgrounds/Battle/bg_battle_outer", r.ResourcePath);
            Assert.IsFalse(r.UseFigureVeil);
            Assert.IsNull(r.DimOverride);
        }

        [TestCase(40)]
        [TestCase(80)]
        public void Resolve_Anchor_UsesShippedDim_OverPlayerSetting(int playerPercent)
        {
            var r = BattleBackdropRules.Resolve(Regions(), null, "enc_mid_static", "", false, p => true);
            Assert.AreEqual("anchor", r.RegionKey);
            Assert.AreEqual(0.30f, global::Assets.Resources.Scripts.Economy.Domain.BattleVisualSettingsRules.EffectiveDim(r.DimOverride, playerPercent), 1e-5f);
            var outer = BattleBackdropRules.Resolve(Regions(), null, "enc_outer_main", "", false, p => true);
            Assert.AreEqual(playerPercent / 100f, global::Assets.Resources.Scripts.Economy.Domain.BattleVisualSettingsRules.EffectiveDim(outer.DimOverride, playerPercent), 1e-5f);
        }

        [Test]
        public void Resolve_MissingSprite_FallsBackToBackground2_WithVeil()
        {
            var r = BattleBackdropRules.Resolve(Regions(), null, "enc_outer_main", "", false, p => false);
            Assert.AreEqual(BattleBackdropSource.Default, r.Source);
            Assert.AreEqual(BattleBackdropRules.DefaultResourcePath, r.ResourcePath);
            Assert.AreEqual("Images/Background/Background2", r.ResourcePath);
            Assert.IsTrue(r.UseFigureVeil);
        }

        [Test]
        public void Resolve_EncounterOverride_BeatsRegion_AndFallsThroughWhenMissing()
        {
            var overrides = new List<BattleBackdropEntry>
            {
                new BattleBackdropEntry { Key = "enc_outer_s3", ResourcePath = "X/custom", DimOverride = 0.5f, TintA = 0.2f }
            };
            var hit = BattleBackdropRules.Resolve(Regions(), overrides, "enc_outer_s3", "", false, p => true);
            Assert.AreEqual(BattleBackdropSource.EncounterOverride, hit.Source);
            Assert.AreEqual("X/custom", hit.ResourcePath);
            Assert.AreEqual(0.5f, hit.DimOverride.Value, 1e-5f);
            Assert.IsTrue(hit.HasTint);

            var miss = BattleBackdropRules.Resolve(Regions(), overrides, "enc_outer_s3", "", false, p => p != "X/custom");
            Assert.AreEqual(BattleBackdropSource.Region, miss.Source);
            Assert.AreEqual("Images/Backgrounds/Battle/bg_battle_outer", miss.ResourcePath);
        }

        [Test]
        public void Resolve_BossArt_OnlyForBoss_AndOnlyWhenSet()
        {
            var regions = Regions();
            var outer = regions.Find(e => e.Key == "outer");
            regions.Remove(outer);
            outer.BossResourcePath = "X/boss";
            regions.Add(outer);

            Assert.AreEqual(BattleBackdropSource.RegionBoss,
                BattleBackdropRules.Resolve(regions, null, "enc_outer_boss", "", true, p => true).Source);
            Assert.AreEqual(BattleBackdropSource.Region,
                BattleBackdropRules.Resolve(regions, null, "enc_outer_main", "", false, p => true).Source);
            // Empty boss art (the shipped default) uses the region art.
            Assert.AreEqual(BattleBackdropSource.Region,
                BattleBackdropRules.Resolve(Regions(), null, "enc_outer_boss", "", true, p => true).Source);
        }

        [TestCase("enc_outer_boss", true)]
        [TestCase("enc_outer_main", false)]
        [TestCase("enc_outer_s3", false)]
        [TestCase("enc_outer_s5", false)]
        [TestCase("enc_mid_static", false)]
        public void BossTest_MatchesEnemyTierRules(string encounterId, bool boss)
        {
            var encounter = EncounterCatalog.Get(encounterId);
            Assert.IsNotNull(encounter, encounterId);
            Assert.AreEqual(boss, BattleBackdropRules.IsBossEncounter(encounter));
        }

        [Test]
        public void Resolve_ClampsOverrideDimAndTint()
        {
            var regions = new List<BattleBackdropEntry>
            {
                new BattleBackdropEntry { Key = "outer", ResourcePath = "p", DimOverride = 1.7f, TintA = -1f }
            };
            var r = BattleBackdropRules.Resolve(regions, null, "enc_outer_main", "", false, p => true);
            Assert.AreEqual(1f, r.DimOverride.Value, 1e-5f);
            Assert.IsFalse(r.HasTint);
        }
    }
}
