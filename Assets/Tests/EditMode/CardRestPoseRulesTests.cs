using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class CardRestPoseRulesTests
    {
        [Test]
        public void SlotCentreZero_IsARealRestPose_NotReplacedByStaleLivePosition()
        {
            // Boss entrance shake used to leave a pre-layout (130,250) on the card; the slot centre must win.
            CardRestPoseRules.RestPosition(true, 0f, 0f, 130f, 250f, out float x, out float y);
            Assert.AreEqual(0f, x);
            Assert.AreEqual(0f, y);
        }

        [Test]
        public void BeforeCapture_UsesLivePosition()
        {
            CardRestPoseRules.RestPosition(false, 0f, 0f, 12f, -7f, out float x, out float y);
            Assert.AreEqual(12f, x);
            Assert.AreEqual(-7f, y);
        }

        [Test]
        public void ShakeFrame_FollowsCurrentRest_WhenLayoutMovesCardMidShake()
        {
            // Frame 1: rest is the stale pre-layout spot; frame 2: layout re-parented the card to (0,0).
            CardRestPoseRules.ShakeFrame(130f, 250f, 3f, -1f, out float x1, out float y1);
            CardRestPoseRules.ShakeFrame(0f, 0f, 3f, -1f, out float x2, out float y2);
            Assert.AreEqual(133f, x1);
            Assert.AreEqual(249f, y1);
            Assert.AreEqual(3f, x2);
            Assert.AreEqual(-1f, y2);
            // Zero offset (shake finished) lands exactly on the slot centre.
            CardRestPoseRules.ShakeFrame(0f, 0f, 0f, 0f, out float xe, out float ye);
            Assert.AreEqual(0f, xe);
            Assert.AreEqual(0f, ye);
        }
    }
}
