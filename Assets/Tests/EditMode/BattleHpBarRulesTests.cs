using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.World.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class BattleHpBarRulesTests
    {
        [Test]
        public void AlliesAndNormalEnemies_ShareOneGreen_BossDiffers()
        {
            Assert.AreEqual("#34D399", BattleHpBarRules.FillHex(false));
            Assert.AreEqual(BattleHpBarRules.HpFillHex, BattleHpBarRules.FillHex(false));
            Assert.AreNotEqual(BattleHpBarRules.FillHex(false), BattleHpBarRules.FillHex(true));
            Assert.AreNotEqual(BattleHpBarRules.BossFillHex, BattleHpBarRules.BossFrameHex);
        }

        [Test]
        public void TeamBars_GreenBothSides_EnemyCrimsonOnlyInBossFights()
        {
            Assert.AreEqual(BattleHpBarRules.HpFillHex, BattleHpBarRules.TeamBarHex(false, false));
            Assert.AreEqual(BattleHpBarRules.HpFillHex, BattleHpBarRules.TeamBarHex(true, false));
            Assert.AreEqual(BattleHpBarRules.HpFillHex, BattleHpBarRules.TeamBarHex(false, true));
            Assert.AreEqual(BattleHpBarRules.BossFillHex, BattleHpBarRules.TeamBarHex(true, true));
        }

        [TestCase("enc_outer_boss", "outer_flagship", 0, true)]
        [TestCase("enc_mining_boss", "mining_leviathan", 0, true)]
        [TestCase("enc_mid_signal", "mid_signal_core", 0, true)]
        [TestCase("enc_mid_signal", "mid_signal_jammer", 1, false)]
        [TestCase("enc_mid_signal", "mid_signal_guard", 2, false)]
        [TestCase("enc_mid_static", "mid_static_pylon", 0, false)]
        [TestCase("enc_outer_main", "", 0, false)]
        [TestCase("enc_rift_boss", "", 0, true)]
        [TestCase("enc_rift_boss", "", 1, false)]
        [TestCase("enc_abyss_boss", "", 0, true)]
        public void IsBossCard_BossProfileOrLeadSlotOfBossEncounter(string encounter, string profile, int slot, bool expected)
        {
            Assert.AreEqual(expected, BattleHpBarRules.IsBossCard(false, EncounterCatalog.Get(encounter), profile, slot));
        }

        [Test]
        public void IsBossCard_NeverAnAlly()
        {
            Assert.IsFalse(BattleHpBarRules.IsBossCard(true, EncounterCatalog.Get("enc_outer_boss"), "outer_flagship", 0));
            Assert.IsFalse(BattleHpBarRules.IsBossCard(false, null, "", 0));
        }

        [Test]
        public void SlotIndex_FromBattleCardId()
        {
            Assert.AreEqual(2, BattleHpBarRules.SlotIndexFromCardId("mid_signal_guard@enc_mid_signal#2"));
            Assert.AreEqual(0, BattleHpBarRules.SlotIndexFromCardId("@enc_rift_boss#0"));
            Assert.AreEqual(-1, BattleHpBarRules.SlotIndexFromCardId("player_card_7"));
            Assert.AreEqual(-1, BattleHpBarRules.SlotIndexFromCardId(null));
            Assert.AreEqual(-1, BattleHpBarRules.SlotIndexFromCardId("x#"));
        }

        [Test]
        public void BossBar_TallerWithQuarterTicks_StillClearOfEnergyBar()
        {
            CollectionAssert.AreEqual(new[] { 0.25f, 0.5f, 0.75f }, BattleHpBarRules.TickFractions());
            Assert.Greater(BattleHpBarRules.BossBarHeight, CardReadabilityRules.HealthBarHeight);
            float bossBottom = CardReadabilityRules.HealthBarCenterY - BattleHpBarRules.BossBarHeight * 0.5f;
            float energyTop = CardReadabilityRules.EnergyBarCenterY + CardReadabilityRules.EnergyBarHeight * 0.5f;
            Assert.Greater(bossBottom, energyTop);
        }

        [Test]
        public void ResultPanel_SortsAboveCardBars()
        {
            Assert.Greater(CardReadabilityRules.ResultPanelSortingOffset, CardReadabilityRules.BarSortingOffset);
            Assert.Less(CardReadabilityRules.ResultPanelSortingOffset, 120, "stays below Battle Chrome");
        }
    }
}
