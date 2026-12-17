using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;
using UnityEngine;

namespace GalacticFrontier.Tests.EditMode
{
    public class UiFeedbackRulesTests
    {
        [Test]
        public void Defaults_AreValid()
        {
            Assert.IsTrue(UiFeedbackRules.DefaultsAreValid());
        }

        [Test]
        public void ThemeResourcePaths_AreStable()
        {
            Assert.AreEqual("Ui/GfUiFeedbackTheme", UiFeedbackRules.ThemeResourcePath);
            Assert.AreEqual("Ui/GfUiVisualTheme", UiFeedbackRules.VisualThemeResourcePath);
        }

        [Test]
        public void For_ReturnsDistinctColors_ForAttackVsCrit()
        {
            var atk = UiFeedbackRules.For(UiFeedbackRules.Kind.NormalAttack);
            var crit = UiFeedbackRules.For(UiFeedbackRules.Kind.CriticalHit);
            Assert.AreNotEqual(atk.ColorHex, crit.ColorHex);
            Assert.Greater(crit.PeakScale, atk.PeakScale);
            Assert.Greater(crit.ParticleDensity, atk.ParticleDensity);
        }

        [Test]
        public void FeedbackThemeAsset_ExistsUnderResources()
        {
            var theme = Resources.Load(UiFeedbackRules.ThemeResourcePath);
            Assert.IsNotNull(theme, "Missing Resources/" + UiFeedbackRules.ThemeResourcePath + ".asset");
        }

        [Test]
        public void VisualThemeAsset_ExistsUnderResources()
        {
            var theme = Resources.Load(UiFeedbackRules.VisualThemeResourcePath);
            Assert.IsNotNull(theme, "Missing Resources/" + UiFeedbackRules.VisualThemeResourcePath + ".asset");
        }

        [Test]
        public void Invalid_PeakScale_Rejected()
        {
            var bad = new UiFeedbackRules.Spec("#FFFFFF", 0.3f, 2f, 0.5f, 0f);
            Assert.IsFalse(UiFeedbackRules.IsValid(bad));
        }

        [Test]
        public void ReferenceResolutions_HaveUsableContentArea()
        {
            // Mirrors GfUiVisualTheme.LayoutFits without referencing the UI assembly.
            const float nav = 64f;
            const float chromeHeader = 80f + 32f; // TopBar + Breadcrumb
            const float pad = 28f;
            float FitW(float w) => w - pad * 2f - nav;
            float FitH(float h) => h - chromeHeader - pad * 2f;
            Assert.GreaterOrEqual(FitW(1600f), 960f);
            Assert.GreaterOrEqual(FitH(900f), 520f);
            Assert.GreaterOrEqual(FitW(1920f), 960f);
            Assert.GreaterOrEqual(FitH(1080f), 520f);
        }

        [Test]
        public void ShieldAndDebuff_UseCyanAndPurple()
        {
            Assert.AreEqual("#38BDF8", UiFeedbackRules.ShieldAbsorb.ColorHex);
            Assert.AreEqual("#A78BFA", UiFeedbackRules.DebuffApply.ColorHex);
            Assert.AreEqual("#E8A832", UiFeedbackRules.QuestComplete.ColorHex);
        }
    }
}
