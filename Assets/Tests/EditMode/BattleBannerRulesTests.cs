using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class BattleBannerRulesTests
    {
        const float Dash = UiMotionRules.BattleBannerDashSeconds;
        const float Flash = UiMotionRules.BattleBannerFlashSeconds;
        const float Hold = UiMotionRules.BattleBannerHoldSeconds;
        const float Exit = UiMotionRules.BattleBannerExitSeconds;

        static BattleBannerPose At(float t) => BattleBannerRules.Pose(t, Dash, Flash, Hold, Exit);

        [Test]
        public void Timings_AreCrisp_AndFlashIsATenthOfASecond()
        {
            Assert.AreEqual(0.1f, Flash, 1e-5f);
            Assert.Less(Dash, 0.35f);
            float total = BattleBannerRules.TotalSeconds(Dash, Flash, Hold, Exit);
            Assert.Greater(total, 1f);
            Assert.Less(total, 1.6f, "shorter than the old 2s bounce so round 1 starts sooner");
        }

        [Test]
        public void DashIn_StretchesHorizontally_AndCollapsesLetterSpacing()
        {
            var start = At(0f);
            Assert.IsTrue(start.Visible);
            Assert.AreEqual(BattleBannerRules.DashStartScaleX, start.TitleScaleX, 1e-4f);
            Assert.AreEqual(BattleBannerRules.SpacingStart, start.TitleSpacing, 1e-4f);
            Assert.Greater(start.TitleOffsetX, 0f);

            var mid = At(Dash * 0.5f);
            Assert.Less(mid.TitleScaleX, start.TitleScaleX);
            Assert.Greater(mid.TitleScaleX, 1f);
            Assert.Less(mid.TitleSpacing, start.TitleSpacing);
            Assert.AreEqual(0f, mid.Flash);
        }

        [Test]
        public void Landing_FlashesWhite_ThenSettles()
        {
            var land = At(Dash + 0.001f);
            Assert.AreEqual(1f, land.TitleScaleX, 1e-4f);
            Assert.AreEqual(0f, land.TitleOffsetX, 1e-3f);
            Assert.Greater(land.Flash, 0.95f);

            var settled = At(Dash + Flash + Hold * 0.9f);
            Assert.AreEqual(0f, settled.Flash);
            Assert.AreEqual(1f, settled.TitleAlpha);
            Assert.AreEqual(1f, settled.SubtitleAlpha, 1e-4f);
            Assert.AreEqual(BattleBannerRules.SpacingEnd, settled.TitleSpacing, 1e-4f);
            Assert.AreEqual(BattleBannerRules.SubtitleSpacingEnd, settled.SubtitleSpacing, 1e-4f);
        }

        [Test]
        public void Exit_FadesOut_AndHidesAfterTotal()
        {
            float total = BattleBannerRules.TotalSeconds(Dash, Flash, Hold, Exit);
            var exiting = At(total - Exit * 0.3f);
            Assert.Less(exiting.TitleAlpha, 1f);
            Assert.Less(exiting.TitleOffsetX, 0f);
            Assert.IsFalse(At(total).Visible);
            Assert.IsFalse(At(-0.1f).Visible);
        }
    }
}
