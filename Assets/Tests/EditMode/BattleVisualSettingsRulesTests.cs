using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class BattleVisualSettingsRulesTests
    {
        [Test]
        public void Defaults_MediumBlur_FortyPercentDim()
        {
            Assert.AreEqual(BattleBlurLevel.Medium, BattleVisualSettingsRules.DefaultBlur);
            Assert.AreEqual(40, BattleVisualSettingsRules.DefaultDimPercent);
            Assert.AreEqual(0.4f, BattleVisualSettingsRules.DimAlpha(BattleVisualSettingsRules.DefaultDimPercent), 1e-5f);
            Assert.AreEqual(0.4f, BattleLayoutRules.BackdropDim, 1e-5f);
        }

        [TestCase(0f, 30)]
        [TestCase(29f, 30)]
        [TestCase(30f, 30)]
        [TestCase(42f, 40)]
        [TestCase(42.5f, 45)]
        [TestCase(63f, 65)]
        [TestCase(80f, 80)]
        [TestCase(99f, 80)]
        [TestCase(float.NaN, 40)]
        public void Dim_ClampsTo30_80_AndSnapsToFive(float raw, int expected)
        {
            Assert.AreEqual(expected, BattleVisualSettingsRules.ClampDimPercent(raw));
        }

        [Test]
        public void Dim_StepsAreEleven()
        {
            int count = 0;
            for (int p = BattleVisualSettingsRules.MinDimPercent; p <= BattleVisualSettingsRules.MaxDimPercent;
                 p += BattleVisualSettingsRules.DimStepPercent)
            {
                Assert.AreEqual(p, BattleVisualSettingsRules.ClampDimPercent(p));
                count++;
            }
            Assert.AreEqual(11, count);
        }

        [TestCase(-1, BattleBlurLevel.Medium)]
        [TestCase(0, BattleBlurLevel.Off)]
        [TestCase(1, BattleBlurLevel.Light)]
        [TestCase(2, BattleBlurLevel.Medium)]
        [TestCase(3, BattleBlurLevel.Strong)]
        [TestCase(9, BattleBlurLevel.Medium)]
        public void Blur_ClampsUnknownToDefault(int raw, BattleBlurLevel expected)
        {
            Assert.AreEqual(expected, BattleVisualSettingsRules.ClampBlur(raw));
        }

        [Test]
        public void Blur_FourSteps_Ordered_MediumIsThePreSettingsLook()
        {
            Assert.AreEqual(4, BattleVisualSettingsRules.BlurLevels.Length);
            Assert.AreEqual(BattleBlurFilter.None, BattleVisualSettingsRules.Filter(BattleBlurLevel.Off));
            Assert.AreEqual(BattleBlurFilter.Medium, BattleVisualSettingsRules.Filter(BattleBlurLevel.Medium));
            Assert.AreEqual(1f, BattleVisualSettingsRules.BlurIntensity(BattleBlurLevel.Medium), 1e-5f);
            Assert.AreEqual(2f, BattleVisualSettingsRules.BlurWidth(BattleBlurLevel.Medium), 1e-5f);
            Assert.Less(BattleVisualSettingsRules.BlurWidth(BattleBlurLevel.Light), BattleVisualSettingsRules.BlurWidth(BattleBlurLevel.Medium));
            Assert.Greater(BattleVisualSettingsRules.BlurWidth(BattleBlurLevel.Strong), BattleVisualSettingsRules.BlurWidth(BattleBlurLevel.Medium));
            Assert.AreEqual(0f, BattleVisualSettingsRules.BlurIntensity(BattleBlurLevel.Off));
        }

        [Test]
        public void EffectiveDim_OverrideWins_NullUsesPlayer()
        {
            Assert.AreEqual(0.55f, BattleVisualSettingsRules.EffectiveDim(null, 55), 1e-5f);
            Assert.AreEqual(0.25f, BattleVisualSettingsRules.EffectiveDim(0.25f, 55), 1e-5f);
            Assert.AreEqual(0.8f, BattleVisualSettingsRules.EffectiveDim(null, 95), 1e-5f);
        }

        [Test]
        public void DimLabel_IsPercent()
        {
            Assert.AreEqual("40%", BattleVisualSettingsRules.DimLabel(40));
            Assert.AreEqual("80%", BattleVisualSettingsRules.DimLabel(100));
        }
    }
}
