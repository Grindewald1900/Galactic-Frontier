using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace Assets.Tests.EditMode
{
    public class EnemyCardArtRulesTests
    {
        [Test]
        public void TransparentPortrait_UsesTierBackgroundLayering()
        {
            var layering = EnemyCardArtRules.Choose(hasTransparent: true, hasBaked: true);
            Assert.AreEqual(EnemyCardArtRules.Layering.TierBackgroundWithPortrait, layering);
            Assert.IsTrue(EnemyCardArtRules.ShowsTierBackground(layering));
            Assert.IsTrue(EnemyCardArtRules.ShowsBadge(layering));
            Assert.AreEqual("enemy_raider_01", EnemyCardArtRules.TransparentKey("enemy_raider"));
        }

        [Test]
        public void BakedOnlyEnemy_KeepsLegacyPlate()
        {
            var layering = EnemyCardArtRules.Choose(hasTransparent: false, hasBaked: true);
            Assert.AreEqual(EnemyCardArtRules.Layering.BakedPlate, layering);
            Assert.IsFalse(EnemyCardArtRules.ShowsTierBackground(layering));
            Assert.IsFalse(EnemyCardArtRules.ShowsBadge(layering));
            Assert.AreEqual(EnemyCardArtRules.Layering.None, EnemyCardArtRules.Choose(false, false));
            Assert.AreEqual("", EnemyCardArtRules.TransparentKey(null));
        }

        [Test]
        public void TierBackground_FollowsEnemyStage()
        {
            Assert.AreEqual("TierA", EnemyCardArtRules.TierNameForStage(boss: true, elite: false));
            Assert.AreEqual("TierA", EnemyCardArtRules.TierNameForStage(boss: true, elite: true));
            Assert.AreEqual("TierB", EnemyCardArtRules.TierNameForStage(boss: false, elite: true));
            Assert.AreEqual("TierC", EnemyCardArtRules.TierNameForStage(boss: false, elite: false));
            Assert.AreEqual("TierB_Default", EnemyCardArtRules.TierBackgroundKey("TierB"));
            Assert.AreEqual("TierC_Default", EnemyCardArtRules.TierBackgroundKey("None"));
            Assert.AreEqual("TierC_Default", EnemyCardArtRules.TierBackgroundKey(null));
        }

        [Test]
        public void HealthAndEnergyBars_StayAbovePortraitAndHitVfx()
        {
            // Enemy portrait (Character image) and hit VFX renderers (CardEffectManager: root.sortingOrder)
            // share the card canvas order; HP/energy bars sit on nested canvases at +BarSortingOffset
            // (BattleCardReadability.LiftAboveVfx), so the layered enemy art can never cover them.
            Assert.Greater(CardReadabilityRules.BarSortingOffset, 0);
        }
    }
}
