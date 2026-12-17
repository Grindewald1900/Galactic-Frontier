using Assets.Resources.Scripts.Progression.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class RankAttrMultiplierTests
    {
        [Test]
        public void MatchesDesignTable()
        {
            Assert.AreEqual(1.00f, ProgressionRules.RankAttrMultiplier(EnergyRank.F), 1e-4f);
            Assert.AreEqual(1.04f, ProgressionRules.RankAttrMultiplier(EnergyRank.E), 1e-4f);
            Assert.AreEqual(1.08f, ProgressionRules.RankAttrMultiplier(EnergyRank.D), 1e-4f);
            Assert.AreEqual(1.14f, ProgressionRules.RankAttrMultiplier(EnergyRank.C), 1e-4f);
            Assert.AreEqual(1.22f, ProgressionRules.RankAttrMultiplier(EnergyRank.B), 1e-4f);
            Assert.AreEqual(1.32f, ProgressionRules.RankAttrMultiplier(EnergyRank.A), 1e-4f);
            Assert.AreEqual(1.45f, ProgressionRules.RankAttrMultiplier(EnergyRank.S), 1e-4f);
        }

        [Test]
        public void StrictlyIncreasesWithEveryAscend()
        {
            var rank = EnergyRank.F;
            while (rank < EnergyRank.S)
            {
                var next = ProgressionRules.NextRank(rank);
                Assert.Greater(ProgressionRules.RankAttrMultiplier(next), ProgressionRules.RankAttrMultiplier(rank));
                rank = next;
            }
        }

        [Test]
        public void OutOfRangeRanksClamp()
        {
            Assert.AreEqual(1.00f, ProgressionRules.RankAttrMultiplier((EnergyRank)(-3)), 1e-4f);
            Assert.AreEqual(1.45f, ProgressionRules.RankAttrMultiplier((EnergyRank)99), 1e-4f);
        }
    }
}
