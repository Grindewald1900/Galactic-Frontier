using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class CardReadabilityRulesTests
    {
        [Test]
        public void HpLabel_ShowsCurrentOverMax()
        {
            Assert.AreEqual("37/120", CardReadabilityRules.HpLabel(37f, 120f));
            Assert.AreEqual("120/120", CardReadabilityRules.HpLabel(120f, 120f));
        }

        [Test]
        public void HpLabel_RoundsUpAndClamps()
        {
            Assert.AreEqual("1/50", CardReadabilityRules.HpLabel(0.2f, 50f));
            Assert.AreEqual("0/50", CardReadabilityRules.HpLabel(-8f, 50f));
            Assert.AreEqual("50/50", CardReadabilityRules.HpLabel(75f, 50f));
            Assert.AreEqual("0/1", CardReadabilityRules.HpLabel(0f, 0f));
        }

        [Test]
        public void HitAnchor_FacesAttackerAndStaysOnCard()
        {
            float w = CardReadabilityRules.CardWidth, h = CardReadabilityRules.CardHeight;
            CardReadabilityRules.HitAnchor(false, w, h, out float ex, out float ey);
            CardReadabilityRules.HitAnchor(true, w, h, out float px, out float py);
            Assert.Less(ex, -w * 0.35f, "enemy cards are hit on their left edge");
            Assert.Greater(px, w * 0.35f, "player cards are hit on their right edge");
            Assert.LessOrEqual(System.Math.Abs(ex), w * 0.5f);
            Assert.Greater(ey, 0f, "anchor sits in the upper half, away from the bars");
            Assert.Less(ey, h * 0.5f - 30f, "anchor stays below the name strip");
            Assert.AreEqual(ey, py);
        }

        [Test]
        public void HitVfx_IsSmallerAndSofterThanBefore()
        {
            Assert.Less(CardReadabilityRules.HitBurstScale, 1f);
            Assert.Less(CardReadabilityRules.WorldHitEffectScale, 0.5f);
            Assert.Less(CardReadabilityRules.HitBurstAlpha, 1f);
            Assert.Less(CardReadabilityRules.WorldHitEffectAlpha, 1f);
            Assert.Greater(CardReadabilityRules.BarSortingOffset, 0);
        }

        [Test]
        public void Bars_AreThickerThanPrefabAndDoNotOverlap()
        {
            const float prefabBarHeight = 9f;
            Assert.Greater(CardReadabilityRules.HealthBarHeight, prefabBarHeight);
            Assert.Greater(CardReadabilityRules.EnergyBarHeight, prefabBarHeight);
            float healthBottom = CardReadabilityRules.HealthBarCenterY - CardReadabilityRules.HealthBarHeight * 0.5f;
            float energyTop = CardReadabilityRules.EnergyBarCenterY + CardReadabilityRules.EnergyBarHeight * 0.5f;
            float energyBottom = CardReadabilityRules.EnergyBarCenterY - CardReadabilityRules.EnergyBarHeight * 0.5f;
            Assert.Greater(healthBottom, energyTop);
            Assert.Greater(energyBottom, -CardReadabilityRules.CardHeight);
            Assert.LessOrEqual(CardReadabilityRules.BarWidth, CardReadabilityRules.CardWidth - 20f);
            Assert.GreaterOrEqual(CardReadabilityRules.HealthBarHeight, CardReadabilityRules.HpLabelFontSize);
        }

        [Test]
        public void NameStrip_ClearsTierLogo()
        {
            // Logo is 25x25 centred at x=23 from the left edge => right edge at -34.5 in centred coords.
            float nameLeft = CardReadabilityRules.NameOffsetX - CardReadabilityRules.NameWidth * 0.5f;
            Assert.GreaterOrEqual(nameLeft, -CardReadabilityRules.CardWidth * 0.5f + 35.5f);
            float nameRight = CardReadabilityRules.NameOffsetX + CardReadabilityRules.NameWidth * 0.5f;
            Assert.LessOrEqual(nameRight, CardReadabilityRules.CardWidth * 0.5f - 8f);
        }

        [Test]
        public void PortraitBustUv_FullTexture_IsTopCentredSquare()
        {
            CardReadabilityRules.PortraitBustUv(500f, 600f, 0f, 0f, 500f, 600f,
                out float u, out float v, out float uw, out float vh);
            Assert.AreEqual(1f, v + vh, 1e-4f, "crop hugs the top edge (head)");
            Assert.AreEqual(0.5f, u + uw * 0.5f, 1e-4f, "crop is horizontally centred");
            Assert.AreEqual(uw * 500f, vh * 600f, 1e-3f, "crop is square in pixels");
            Assert.Less(vh, 0.5f, "head and shoulders, not full body");
            Assert.GreaterOrEqual(u, 0f);
            Assert.LessOrEqual(u + uw, 1f);
        }

        [Test]
        public void PortraitBustUv_AtlasRect_StaysInsideSpriteRect()
        {
            CardReadabilityRules.PortraitBustUv(2048f, 2048f, 1000f, 200f, 500f, 600f,
                out float u, out float v, out float uw, out float vh);
            Assert.GreaterOrEqual(u * 2048f, 1000f - 1e-3f);
            Assert.LessOrEqual((u + uw) * 2048f, 1500f + 1e-3f);
            Assert.AreEqual(800f, (v + vh) * 2048f, 1e-2f);
            Assert.GreaterOrEqual(v * 2048f, 200f - 1e-3f);
        }

        [Test]
        public void PortraitBustUv_InvalidInput_FallsBackToFullRect()
        {
            CardReadabilityRules.PortraitBustUv(0f, 0f, 0f, 0f, 0f, 0f,
                out float u, out float v, out float uw, out float vh);
            Assert.AreEqual(0f, u);
            Assert.AreEqual(0f, v);
            Assert.AreEqual(1f, uw);
            Assert.AreEqual(1f, vh);
        }
    }
}
