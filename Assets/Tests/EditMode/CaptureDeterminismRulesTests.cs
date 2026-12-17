using System.Collections.Generic;
using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class CaptureDeterminismRulesTests
    {
        [Test]
        public void NormalPlay_KeepsRandomStarterRolls_AndTimeSeeds()
        {
            // deterministic=false: no fixed RNG (game rolls with UnityEngine.Random) and the random seed passes through.
            Assert.IsNull(CaptureDeterminismRules.StarterTierRngSeed(false, "Asra"));
            var seeds = new HashSet<long>();
            for (long ticks = 638_000_000_000_000_000L; ticks < 638_000_000_000_000_050L; ticks++)
                seeds.Add(CaptureDeterminismRules.ResolveBattleSeed(false, "enc_mid_echo", ticks));
            Assert.AreEqual(50, seeds.Count, "normal battles must keep distinct (time-based) seeds");
            Assert.IsFalse(CaptureDeterminismRules.HoldBeforeFirstAction(false, 1));
        }

        [Test]
        public void NormalPlay_TierRollStillVaries()
        {
            // The normal path's roll source is unseeded; different draws give different tiers over many rolls.
            var tiers = new HashSet<int>();
            var unseeded = new System.Random();
            for (int i = 0; i < 200; i++)
                tiers.Add(RollTier(unseeded));
            Assert.Greater(tiers.Count, 1);
        }

        [Test]
        public void CaptureMode_FixesStarterTiersPerCharacter()
        {
            var a1 = CaptureDeterminismRules.StarterTierRngSeed(true, "Asra");
            var a2 = CaptureDeterminismRules.StarterTierRngSeed(true, "Asra");
            var m = CaptureDeterminismRules.StarterTierRngSeed(true, "Magki");
            Assert.IsTrue(a1.HasValue);
            Assert.AreEqual(a1, a2);
            Assert.AreNotEqual(a1, m);
            Assert.AreEqual(RollTier(new System.Random(a1.Value)), RollTier(new System.Random(a2.Value)));
        }

        [Test]
        public void CaptureMode_BattleSeedIsPerEncounterConstant()
        {
            long s1 = CaptureDeterminismRules.ResolveBattleSeed(true, "enc_mid_echo", 111);
            long s2 = CaptureDeterminismRules.ResolveBattleSeed(true, "enc_mid_echo", 999);
            long other = CaptureDeterminismRules.ResolveBattleSeed(true, "enc_mid_patrol", 111);
            Assert.AreEqual(s1, s2);
            Assert.AreNotEqual(s1, other);
            Assert.IsTrue(CaptureDeterminismRules.HoldBeforeFirstAction(true, 1));
            Assert.IsFalse(CaptureDeterminismRules.HoldBeforeFirstAction(true, 2));
        }

        [Test]
        public void Fnv1a_IsStable()
        {
            Assert.AreEqual(2166136261u, CaptureDeterminismRules.Fnv1a(""));
            Assert.AreEqual(0xE40C292Cu, CaptureDeterminismRules.Fnv1a("a"));
        }

        // Same shape as CardDataManager.GetCardTier: weighted roll over E..S.
        static int RollTier(System.Random rng)
        {
            int[] weights = { 5000, 3000, 1500, 400, 90, 10 };
            int total = 0;
            foreach (var w in weights) total += w;
            int roll = rng.Next(1, total + 1), acc = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                acc += weights[i];
                if (roll <= acc) return i;
            }
            return weights.Length - 1;
        }
    }
}
