using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class UiFontScaleRulesTests
    {
        [Test]
        public void Options_AreTheThreeApprovedSteps_DefaultIs125()
        {
            CollectionAssert.AreEqual(new[] { 1f, 1.25f, 1.4f }, UiFontScaleRules.Options);
            Assert.AreEqual(1.25f, UiFontScaleRules.Default);
            Assert.AreEqual(1, UiFontScaleRules.IndexOf(UiFontScaleRules.Default));
        }

        [TestCase(1f, 1f)]
        [TestCase(1.25f, 1.25f)]
        [TestCase(1.4f, 1.4f)]
        [TestCase(1.39f, 1.4f)]
        [TestCase(0f, 1.25f)]
        [TestCase(-3f, 1.25f)]
        [TestCase(2.5f, 1.25f)]
        [TestCase(float.NaN, 1.25f)]
        public void Sanitize_SnapsToOptionsOrDefault(float stored, float expected)
        {
            Assert.AreEqual(expected, UiFontScaleRules.Sanitize(stored), 1e-5f);
        }

        [Test]
        public void Scaled_MatchesPlanSizes_AndRoundsToHalfPoints()
        {
            Assert.AreEqual(14f, UiFontScaleRules.Scaled(14f, 1f));
            Assert.AreEqual(17.5f, UiFontScaleRules.Scaled(14f, 1.25f));
            Assert.AreEqual(19.5f, UiFontScaleRules.Scaled(14f, 1.4f)); // 19.6 -> 19.5
            Assert.AreEqual(14f, UiFontScaleRules.Scaled(11f, 1.25f), 0.5f); // caption 11 -> ~14
            Assert.AreEqual(0f, UiFontScaleRules.Scaled(0f, 1.4f));
        }

        [Test]
        public void AutoFit_OnlyWhenEnlarged_AndNeverBelowDesignSize()
        {
            Assert.IsFalse(UiFontScaleRules.UsesAutoFit(1f));
            Assert.IsTrue(UiFontScaleRules.UsesAutoFit(1.25f));
            Assert.IsTrue(UiFontScaleRules.UsesAutoFit(1.4f));
            Assert.AreEqual(14f, UiFontScaleRules.MinFitSize(14f));
            Assert.LessOrEqual(UiFontScaleRules.MinFitSize(14f), UiFontScaleRules.Scaled(14f, 1.4f));
        }

        [Test]
        public void Percent_Labels()
        {
            Assert.AreEqual("100%", UiFontScaleRules.Percent(1f));
            Assert.AreEqual("125%", UiFontScaleRules.Percent(1.25f));
            Assert.AreEqual("140%", UiFontScaleRules.Percent(1.4f));
        }
    }
}
