using Assets.Resources.Scripts.Battle.Domain;
using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class WinRateBarRulesTests
    {
        [Test]
        public void SwingThreshold_MatchesBackend()
        {
            Assert.AreEqual(BattleWinRateEstimator.SwingThreshold, WinRateBarRules.SwingThreshold, 1e-6f);
        }

        [Test]
        public void NoSnapshotYet_ShowsNeutralHalf_NotZero()
        {
            bool has = WinRateBarRules.HasData(0f, false, false, 0, 0);
            Assert.IsFalse(has);
            Assert.AreEqual(0.5f, WinRateBarRules.AllyFill(0f, false, has));
            Assert.AreEqual("--", WinRateBarRules.PercentLabel(0, false, has));
            Assert.AreEqual(WinRateBarTag.None, WinRateBarRules.Tag(false, false, 0f, has));
        }

        [Test]
        public void Prior_IsMarkedAsEstimate_AndDimmed()
        {
            Assert.IsTrue(WinRateBarRules.HasData(0.63f, true, false, 0, 0));
            Assert.AreEqual("~63%", WinRateBarRules.PercentLabel(63, true, true));
            Assert.AreEqual(WinRateBarTag.Estimate, WinRateBarRules.Tag(true, false, 0.63f, true));
            Assert.Less(WinRateBarRules.FillAlpha(true, true), WinRateBarRules.FillAlpha(false, true));
        }

        [TestCase(0.63f, 63, 37)]
        [TestCase(0.004f, 1, 99)]
        [TestCase(0.999f, 99, 1)]
        [TestCase(0.5f, 50, 50)]
        public void InProgress_ClampedTo1To99_AndSidesSumTo100(float rate, int ally, int enemy)
        {
            float fill = WinRateBarRules.AllyFill(rate, false, true);
            Assert.AreEqual(ally, WinRateBarRules.AllyPercent(fill));
            Assert.AreEqual(enemy, WinRateBarRules.EnemyPercent(fill));
            Assert.AreEqual(100, WinRateBarRules.AllyPercent(fill) + WinRateBarRules.EnemyPercent(fill));
        }

        [Test]
        public void Final_IsSolid_100_0_WithResultTag_AndNoDivider()
        {
            Assert.AreEqual(1f, WinRateBarRules.AllyFill(1f, true, true));
            Assert.AreEqual(0f, WinRateBarRules.AllyFill(0f, true, true));
            Assert.AreEqual("100%", WinRateBarRules.PercentLabel(100, false, true));
            Assert.AreEqual("0%", WinRateBarRules.PercentLabel(0, false, true));
            Assert.AreEqual(WinRateBarTag.Victory, WinRateBarRules.Tag(false, true, 1f, true));
            Assert.AreEqual(WinRateBarTag.Defeat, WinRateBarRules.Tag(false, true, 0f, true));
            Assert.IsFalse(WinRateBarRules.ShowDivider(true));
            Assert.IsTrue(WinRateBarRules.ShowDivider(false));
        }

        [TestCase(true, 0.02f, false, true)]
        [TestCase(false, 0.15f, false, true)]
        [TestCase(false, -0.2f, false, true)]
        [TestCase(false, 0.14f, false, false)]
        [TestCase(true, 0.5f, true, false)]
        public void Flash_OnSwingOrFifteenPointMove_NeverOnFinal(bool swing, float delta, bool final, bool expected)
        {
            Assert.AreEqual(expected, WinRateBarRules.ShouldFlash(swing, delta, final));
        }

        [Test]
        public void Flash_NotOnPriorJitter()
        {
            Assert.IsFalse(WinRateBarRules.ShouldFlash(false, 0.3f, false, isPrior: true));
            Assert.IsTrue(WinRateBarRules.ShouldFlash(false, 0.3f, false, isPrior: false));
        }

        [Test]
        public void Divider_FollowsTheSplit()
        {
            Assert.AreEqual(0f, WinRateBarRules.DividerX(0f, 800f));
            Assert.AreEqual(504f, WinRateBarRules.DividerX(0.63f, 800f), 1e-3f);
            Assert.AreEqual(800f, WinRateBarRules.DividerX(2f, 800f));
        }

        [TestCase(1f)]
        [TestCase(1.25f)]
        [TestCase(1.4f)]
        public void Layout_FitsLogOpenAnd43_AtEveryFontScale(float scale)
        {
            // Strip spans the chrome; the log drawer sits above the strip, so the strip is the full canvas width.
            // 4:3 at 1080 height with match 0.5 is ~1663 reference units wide; keep a generous floor at 1200.
            foreach (var width in new[] { 1920f, 1663f, 1200f })
            {
                float bar = WinRateBarRules.BarWidth(width, scale);
                Assert.GreaterOrEqual(bar, WinRateBarRules.MinBarWidth, $"w={width} s={scale}");
                float inset = WinRateBarRules.BarInset(width, scale);
                Assert.GreaterOrEqual(inset - WinRateBarRules.SideMargin - WinRateBarRules.SideGap,
                    WinRateBarRules.SideBlockWidth);
            }
            Assert.GreaterOrEqual(WinRateBarRules.SideBlockWidthAt(scale), WinRateBarRules.SideBlockWidth * scale - 0.01f);
        }

        [Test]
        public void FlashAlpha_RisesThenFades()
        {
            Assert.AreEqual(0f, WinRateBarRules.FlashAlpha(0f));
            Assert.AreEqual(1f, WinRateBarRules.FlashAlpha(0.2f), 1e-4f);
            Assert.AreEqual(0f, WinRateBarRules.FlashAlpha(1f), 1e-4f);
        }

        [Test]
        public void FillMotion_IsThreeTenthsOfASecond()
        {
            Assert.AreEqual(0.3f, UiMotionRules.WinRateFillSeconds, 1e-5f);
            Assert.Greater(UiMotionRules.WinRateFlashSeconds, UiMotionRules.WinRateFillSeconds);
        }
    }
}
