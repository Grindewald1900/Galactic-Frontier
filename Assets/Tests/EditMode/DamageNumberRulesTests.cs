using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class DamageNumberRulesTests
    {
        [Test]
        public void Classify_PicksMissHealCritNormal()
        {
            Assert.AreEqual(DamageNumberRules.Kind.Miss, DamageNumberRules.Classify(true, false, 2f));
            Assert.AreEqual(DamageNumberRules.Kind.Heal, DamageNumberRules.Classify(false, true, 1f));
            Assert.AreEqual(DamageNumberRules.Kind.Critical, DamageNumberRules.Classify(false, false, 1.5f));
            Assert.AreEqual(DamageNumberRules.Kind.Normal, DamageNumberRules.Classify(false, false, 1f));
        }

        [Test]
        public void Colours_WhiteYellowGreen()
        {
            Assert.AreEqual("#FFFFFF", DamageNumberRules.Hex(DamageNumberRules.Kind.Normal));
            Assert.AreEqual(DamageNumberRules.CriticalHex, DamageNumberRules.Hex(DamageNumberRules.Kind.Critical));
            Assert.AreEqual(DamageNumberRules.HealHex, DamageNumberRules.Hex(DamageNumberRules.Kind.Heal));
            Assert.AreNotEqual(DamageNumberRules.Hex(DamageNumberRules.Kind.Normal), DamageNumberRules.Hex(DamageNumberRules.Kind.Critical));
        }

        [Test]
        public void Labels()
        {
            Assert.AreEqual("-12", DamageNumberRules.Label(DamageNumberRules.Kind.Normal, 11.6f));
            Assert.AreEqual("-7", DamageNumberRules.Label(DamageNumberRules.Kind.Critical, 7f));
            Assert.AreEqual("+30", DamageNumberRules.Label(DamageNumberRules.Kind.Heal, 30f));
            Assert.AreEqual("MISS", DamageNumberRules.Label(DamageNumberRules.Kind.Miss, 0f));
        }

        [Test]
        public void Pops_StartAboveTheCard_NeverOnThePortrait()
        {
            for (int i = 0; i < 12; i++)
            {
                DamageNumberRules.StartOffset(i, 200f, out float x, out float y);
                Assert.Greater(y, 100f, $"index {i}");
                Assert.LessOrEqual(System.Math.Abs(x), 70f, $"index {i}");
            }
        }

        [Test]
        public void ConsecutivePops_DoNotShareAStartPoint()
        {
            for (int i = 0; i < 5; i++)
            {
                DamageNumberRules.StartOffset(i, 200f, out float ax, out float ay);
                DamageNumberRules.StartOffset(i + 1, 200f, out float bx, out float by);
                Assert.IsFalse(ax == bx && ay == by, $"index {i}");
            }
        }

        [Test]
        public void Fade_HoldsThenFades()
        {
            Assert.AreEqual(1f, DamageNumberRules.FadeAlpha(0f));
            Assert.AreEqual(1f, DamageNumberRules.FadeAlpha(0.5f));
            Assert.AreEqual(0.5f, DamageNumberRules.FadeAlpha(0.75f), 1e-4f);
            Assert.AreEqual(0f, DamageNumberRules.FadeAlpha(1f));
            Assert.Greater(DamageNumberRules.RiseUnits, 0f);
        }

        [Test]
        public void ClassifyHit_BlockedHitIsBlock_MissWins_NeverMinusZero()
        {
            Assert.AreEqual(DamageNumberRules.Kind.Block, DamageNumberRules.ClassifyHit(false, true, false, 1f));
            Assert.AreEqual(DamageNumberRules.Kind.Block, DamageNumberRules.ClassifyHit(false, true, false, 2f));
            Assert.AreEqual(DamageNumberRules.Kind.Miss, DamageNumberRules.ClassifyHit(true, true, false, 1f));
            Assert.AreEqual(DamageNumberRules.Kind.Heal, DamageNumberRules.ClassifyHit(false, true, true, 1f));
            Assert.AreEqual(DamageNumberRules.Kind.Normal, DamageNumberRules.ClassifyHit(false, false, false, 1f));
            Assert.AreEqual("BLOCK", DamageNumberRules.Label(DamageNumberRules.ClassifyHit(false, true, false, 1f), 0f));
            Assert.AreEqual(DamageNumberRules.BlockHex, DamageNumberRules.Hex(DamageNumberRules.Kind.Block));
            Assert.AreEqual("格挡", DamageNumberRules.BlockLogZh);
            Assert.AreEqual("blocked", DamageNumberRules.BlockLogEn);
        }

        [Test]
        public void FeedStack_OlderPopStaysAFullTextHeightAboveNewer()
        {
            Assert.GreaterOrEqual(DamageNumberRules.RowStep, DamageNumberRules.PopTextHeight);
            // An older pop (pushed up one row) has always risen at least as far as the newer one.
            for (float pNew = 0f; pNew <= 1f; pNew += 0.1f)
                for (float pOld = pNew; pOld <= 1f; pOld += 0.1f)
                {
                    float gap = DamageNumberRules.PopHeight(1, pOld) - DamageNumberRules.PopHeight(0, pNew);
                    Assert.GreaterOrEqual(gap, DamageNumberRules.PopTextHeight, $"old {pOld:0.0} new {pNew:0.0}");
                }
            Assert.AreEqual(0f, DamageNumberRules.StackOffsetY(-1));
            Assert.AreEqual(2f * DamageNumberRules.RowStep, DamageNumberRules.StackOffsetY(2));
        }

        [Test]
        public void PickSlot_LowestFree_ElseOldest()
        {
            Assert.AreEqual(0, DamageNumberRules.PickSlot(new[] { false, false, false }, new float[3]));
            Assert.AreEqual(1, DamageNumberRules.PickSlot(new[] { true, false, false }, new float[3]));
            Assert.AreEqual(2, DamageNumberRules.PickSlot(new[] { true, true, false }, new float[3]));
            Assert.AreEqual(1, DamageNumberRules.PickSlot(new[] { true, true, true }, new[] { 5f, 2f, 3f }));
            Assert.AreEqual(0, DamageNumberRules.PickSlot(null, null));
        }

        [Test]
        public void SameMomentPops_StartAThemeStaggerApart()
        {
            float stagger = UiMotionRules.DamagePopStaggerSeconds;
            Assert.Greater(stagger, 0f);
            Assert.AreEqual(0f, DamageNumberRules.StartDelay(0, stagger));
            Assert.AreEqual(stagger, DamageNumberRules.StartDelay(1, stagger), 1e-5f);
            Assert.AreEqual(2f * stagger, DamageNumberRules.StartDelay(2, stagger), 1e-5f);
            Assert.AreEqual(0f, DamageNumberRules.StartDelay(-3, stagger));
        }

        [Test]
        public void PopPhase_HiddenDuringDelay_ThenRises()
        {
            Assert.IsFalse(DamageNumberRules.PopPhase(0.05f, 0.1f, 0.5f, out float p0));
            Assert.AreEqual(0f, p0);
            Assert.IsTrue(DamageNumberRules.PopPhase(0.35f, 0.1f, 0.5f, out float p1));
            Assert.AreEqual(0.5f, p1, 1e-5f);
            Assert.IsTrue(DamageNumberRules.PopPhase(2f, 0.1f, 0.5f, out float p2));
            Assert.AreEqual(1f, p2);
        }

        [Test]
        public void IndexFromName_ParsesDamageInfoSuffix()
        {
            Assert.AreEqual(0, DamageNumberRules.IndexFromName("DamageInfo1"));
            Assert.AreEqual(5, DamageNumberRules.IndexFromName("DamageInfo6"));
            Assert.AreEqual(0, DamageNumberRules.IndexFromName("DamageInfo"));
            Assert.AreEqual(0, DamageNumberRules.IndexFromName(null));
        }
    }
}
