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
        public void IndexFromName_ParsesDamageInfoSuffix()
        {
            Assert.AreEqual(0, DamageNumberRules.IndexFromName("DamageInfo1"));
            Assert.AreEqual(5, DamageNumberRules.IndexFromName("DamageInfo6"));
            Assert.AreEqual(0, DamageNumberRules.IndexFromName("DamageInfo"));
            Assert.AreEqual(0, DamageNumberRules.IndexFromName(null));
        }
    }
}
