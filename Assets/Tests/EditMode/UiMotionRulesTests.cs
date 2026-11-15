using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;
using UnityEngine;

namespace GalacticFrontier.Tests.EditMode
{
    public class UiMotionRulesTests
    {
        [Test]
        public void Defaults_AreValid()
        {
            Assert.IsTrue(UiMotionRules.DefaultsAreValid());
        }

        [Test]
        public void ThemeResourcePath_IsStable()
        {
            Assert.AreEqual("Ui/GfUiMotionTheme", UiMotionRules.ThemeResourcePath);
        }

        [Test]
        public void ThemeAsset_ExistsUnderResources()
        {
            var theme = Resources.Load(UiMotionRules.ThemeResourcePath);
            Assert.IsNotNull(theme, "Missing Resources/" + UiMotionRules.ThemeResourcePath + ".asset");
        }

        [Test]
        public void Invalid_HoverScale_Rejected()
        {
            Assert.IsFalse(UiMotionRules.IsValid(
                UiMotionRules.HoverLiftPixels,
                UiMotionRules.HoverLiftSeconds,
                0.5f,
                UiMotionRules.PlayFlightSeconds,
                UiMotionRules.HitShakeSeconds,
                UiMotionRules.HitShakeStrength,
                UiMotionRules.HitPulseScale,
                UiMotionRules.HitPulseSeconds,
                UiMotionRules.DamagePopSeconds,
                UiMotionRules.DamagePopRisePixels,
                UiMotionRules.PanelEnterSeconds));
        }
    }
}
