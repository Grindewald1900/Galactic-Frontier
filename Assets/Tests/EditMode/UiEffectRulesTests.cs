using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class UiEffectRulesTests
    {
        [Test]
        public void RarityGlow_IncreasesWithTierRank()
        {
            float e = UiEffectRules.RarityGlowIntensity(1);
            float ss = UiEffectRules.RarityGlowIntensity(7);
            Assert.Greater(e, 0f);
            Assert.Greater(ss, e);
            Assert.LessOrEqual(ss, UiEffectRules.RarityGlowIntensityMax);
            Assert.AreEqual(0f, UiEffectRules.RarityGlowIntensity(0));
        }

        [Test]
        public void MaskScrollSampling_StaysCrisp()
        {
            Assert.IsTrue(UiEffectRules.IsMaskScrollCompatibleSampling(0f));
            Assert.IsTrue(UiEffectRules.IsMaskScrollCompatibleSampling(UiEffectRules.MaxSamplingForMaskedUi));
            Assert.IsFalse(UiEffectRules.IsMaskScrollCompatibleSampling(0.9f));
        }

        [Test]
        public void OutlineDistance_IsReadable()
        {
            Assert.IsTrue(UiEffectRules.OutlineDistanceReadable(UiEffectRules.SelectedOutlineDistance));
            Assert.IsFalse(UiEffectRules.OutlineDistanceReadable(0.2f));
        }
    }
}
