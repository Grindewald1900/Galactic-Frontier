using Assets.Resources.Scripts.Battle.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class CardBalanceRulesTests
    {
        [Test]
        public void Level1Base_MatchesSharedPowerContract()
        {
            var p = CardBalanceRules.Level1Base.Power;
            Assert.AreEqual(242, p);
            Assert.AreEqual(p, CombatPowerRules.Score(100f, 10f, 10f, 30f, 0.8f, 0.1f, 0.1f, 1.2f, 0f, 10f));
        }

        [Test]
        public void GrowthCurve_IncreasesMonotonically()
        {
            var prev = 0;
            foreach (var sample in CardBalanceRules.GrowthCurveSample("Mechanician", 15))
            {
                Assert.Greater(sample.PowerE, prev);
                Assert.GreaterOrEqual(sample.PowerB, sample.PowerE);
                Assert.GreaterOrEqual(sample.PowerA, sample.PowerB);
                prev = sample.PowerE;
            }
        }

        [Test]
        public void RoleBudgets_KeepPowerNearCurve()
        {
            var baseline = CardBalanceRules.ExpectedPower(5, "Default", "E");
            foreach (var arch in new[] { "Assassin", "Magician", "Mechanician", "Monster", "Warrior", "Potioneer" })
            {
                var power = CardBalanceRules.ExpectedPower(5, arch, "E");
                Assert.IsTrue(
                    CardBalanceRules.IsOnCurve(power, baseline, 0.25f),
                    arch + " power " + power + " vs baseline " + baseline);
            }
        }

        [Test]
        public void RosterKits_AllOnExpectedCurve()
        {
            foreach (var kit in CardBalanceRules.RosterKits())
            {
                var expected = CardBalanceRules.ExpectedPower(1, kit.Archetype, "E");
                Assert.AreEqual(expected, kit.PowerLv1E, kit.Name);
                Assert.IsTrue(kit.PowerLv5B > kit.PowerLv1E, kit.Name);
                Assert.IsTrue(kit.PowerLv10A > kit.PowerLv5B, kit.Name);
            }
        }

        [Test]
        public void ExpertiseMidpoints_AreDeterministicAndOrdered()
        {
            Assert.Greater(CardBalanceRules.ExpertiseMidpoint("SS"), CardBalanceRules.ExpertiseMidpoint("S"));
            Assert.Greater(CardBalanceRules.ExpertiseMidpoint("A"), CardBalanceRules.ExpertiseMidpoint("E"));
            Assert.AreEqual(0.205f, CardBalanceRules.ExpertiseMidpoint("TierB"), 1e-5f);
        }

        [Test]
        public void MarkdownTable_IsNonEmpty()
        {
            var md = CardBalanceRules.BuildMarkdownTable();
            Assert.IsTrue(md.Contains("| Asra |"));
            Assert.IsTrue(md.Contains("| Cole |"));
            Assert.IsTrue(md.Contains("| Pax |"));
            Assert.IsTrue(md.Contains("| Flint |"));
        }
    }
}
