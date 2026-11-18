using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class CardBadgeRulesTests
    {
        [TestCase("TierA", true)]
        [TestCase("TierE", true)]
        [TestCase("TierS", false)]
        [TestCase("TierSS", false)]
        [TestCase("None", false)]
        [TestCase("", false)]
        public void OnlyAtoE_HaveCoinArt(string tier, bool expected)
        {
            Assert.AreEqual(expected, CardBadgeRules.HasBadgeArt(tier));
        }

        [TestCase("TierS", "S")]
        [TestCase("TierSS", "SS")]
        [TestCase("TierA", "A")]
        [TestCase("None", "")]
        public void Letter_FromTierName(string tier, string expected)
        {
            Assert.AreEqual(expected, CardBadgeRules.Letter(tier));
        }

        [Test]
        public void Fallback_S_And_SS_DifferInColour()
        {
            CardBadgeRules.FallbackColors("TierS", out _, out _, out _, out float sr, out float sg, out float sb);
            CardBadgeRules.FallbackColors("TierSS", out _, out _, out _, out float xr, out float xg, out float xb);
            Assert.IsTrue(sr != xr || sg != xg || sb != xb);
        }
    }
}
