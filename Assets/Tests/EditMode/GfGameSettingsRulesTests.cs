using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class GfGameSettingsRulesTests
    {
        [Test]
        public void Volume_IsClampedToUnitRange()
        {
            Assert.AreEqual(0f, GfGameSettingsRules.ClampVolume(-0.5f));
            Assert.AreEqual(1f, GfGameSettingsRules.ClampVolume(1.7f));
            Assert.AreEqual(0.4f, GfGameSettingsRules.ClampVolume(0.4f), 0.0001f);
            Assert.AreEqual(GfGameSettingsRules.DefaultVolume, GfGameSettingsRules.ClampVolume(float.NaN));
            Assert.AreEqual(0.25f, GfGameSettingsRules.ChannelVolume(0.5f, 0.5f), 0.0001f);
        }

        [Test]
        public void FrameCap_And_BattleSpeed_FallBackToDefaults()
        {
            Assert.AreEqual(60, GfGameSettingsRules.SanitizeFrameCap(60));
            Assert.AreEqual(0, GfGameSettingsRules.SanitizeFrameCap(45));
            Assert.AreEqual(2f, GfGameSettingsRules.SanitizeBattleSpeed(2f));
            Assert.AreEqual(1f, GfGameSettingsRules.SanitizeBattleSpeed(3f));
        }

        [Test]
        public void Resolutions_AreDeduplicatedSortedAndMatched()
        {
            var list = GfGameSettingsRules.UniqueResolutions(new[]
            {
                (1920, 1080), (1280, 720), (1920, 1080), (640, 480), (2560, 1440)
            });
            Assert.AreEqual(3, list.Count);
            Assert.AreEqual((1280, 720), list[0]);
            Assert.AreEqual((2560, 1440), list[2]);
            Assert.AreEqual(1, GfGameSettingsRules.FindResolutionIndex(list, 1920, 1080));
            Assert.AreEqual(0, GfGameSettingsRules.FindResolutionIndex(list, 1366, 768));
            Assert.AreEqual(-1, GfGameSettingsRules.FindResolutionIndex(null, 1, 1));
        }
    }

    public class GfUiMotionPolicyRulesTests
    {
        [Test]
        public void ReducedMotion_ZeroesDurationsAndOffsets()
        {
            Assert.AreEqual(0f, GfUiMotionPolicyRules.ScaleDuration(0.2f, true));
            Assert.AreEqual(0.2f, GfUiMotionPolicyRules.ScaleDuration(0.2f, false), 0.0001f);
            Assert.AreEqual(0f, GfUiMotionPolicyRules.ScaleOffset(14f, true));
            Assert.AreEqual(14f, GfUiMotionPolicyRules.ScaleOffset(14f, false));
        }

        [Test]
        public void MotionTokens_ArePositiveAndOrdered()
        {
            Assert.Greater(GfUiMotionPolicyRules.PageTransitionSeconds, 0f);
            Assert.Greater(GfUiMotionPolicyRules.ModalOpenSeconds, GfUiMotionPolicyRules.ModalCloseSeconds);
            Assert.That(GfUiMotionPolicyRules.ModalStartScale, Is.InRange(0.9f, 1f));
            Assert.That(GfUiMotionPolicyRules.HoverGlowAlpha, Is.InRange(0.1f, 1f));
        }

        [Test]
        public void AutoAttach_SkipsAlreadyAnimatedInteractables()
        {
            Assert.IsTrue(GfUiMotionPolicyRules.ShouldAutoAttach(false, false, false));
            Assert.IsFalse(GfUiMotionPolicyRules.ShouldAutoAttach(true, false, false));
            Assert.IsFalse(GfUiMotionPolicyRules.ShouldAutoAttach(false, true, false));
            Assert.IsFalse(GfUiMotionPolicyRules.ShouldAutoAttach(false, false, true));
        }

        [Test]
        public void ReducedMotionPrefKey_IsSharedWithSettings()
        {
            Assert.AreEqual(GfGameSettingsRules.ReducedMotionKey, GfUiMotionPolicyRules.ReducedMotionPrefKey);
        }
    }
}
