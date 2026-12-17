using System.Collections.Generic;
using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class BattleVfxRulesTests
    {
        [Test]
        public void Hits_ImpactOrExplosion_OnHitEdge_NoneWhenNothingLanded()
        {
            Assert.AreEqual(BattleVfxKind.Impact, BattleVfxRules.ForHit(true, false, false));
            Assert.AreEqual(BattleVfxKind.Explosion, BattleVfxRules.ForHit(true, true, false));
            Assert.AreEqual(BattleVfxKind.Explosion, BattleVfxRules.ForHit(true, false, true));
            Assert.AreEqual(BattleVfxKind.None, BattleVfxRules.ForHit(false, true, true));
            Assert.AreEqual(BattleVfxAnchor.HitEdge, BattleVfxRules.AnchorFor(BattleVfxKind.Impact));
            Assert.AreEqual(BattleVfxAnchor.HitEdge, BattleVfxRules.AnchorFor(BattleVfxKind.Explosion));
            Assert.IsFalse(BattleVfxRules.Persists(BattleVfxKind.Impact));
        }

        // Real skills build debuffs with new DebuffEntity(): the unused field keeps its enum default
        // (DamageType 0 = Bleeding, ControllType 0 = Frozen), so the debuff type decides which one counts.
        [TestCase("Damage", "Burning", "Frozen", BattleVfxKind.Burning)]       // Asra burn
        [TestCase("Controll", "Bleeding", "Stunned", BattleVfxKind.Electrified)] // Magki stun
        [TestCase("Controll", "Bleeding", "Frozen", BattleVfxKind.Frozen)]     // freeze templates / Sernia
        [TestCase("Damage", "Bleeding", "Frozen", BattleVfxKind.Bleeding)]
        [TestCase("Damage", "Poisoned", "Frozen", BattleVfxKind.Poisoned)]
        [TestCase("Damage", "Radiated", "Frozen", BattleVfxKind.Radiated)]
        [TestCase("Damage", "Electrified", "Frozen", BattleVfxKind.Electrified)]
        [TestCase("Controll", "Bleeding", "Slowed", BattleVfxKind.Frozen)]
        [TestCase("Controll", "Bleeding", "Silenced", BattleVfxKind.Radiated)]
        [TestCase("Controll", "Bleeding", "Blinded", BattleVfxKind.None)]
        [TestCase("Damage", "None", "Frozen", BattleVfxKind.None)]
        [TestCase("AttributeDown", "Bleeding", "Frozen", BattleVfxKind.None)]
        [TestCase("None", "Burning", "Stunned", BattleVfxKind.None)]
        public void Statuses_MapDeterministically(string debuff, string damage, string control, BattleVfxKind expected)
        {
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(expected, BattleVfxRules.ForStatus(debuff, damage, control));
        }

        [Test]
        public void StatusEffects_PlayAtFeet_AndPersist()
        {
            foreach (var k in new[] { BattleVfxKind.Bleeding, BattleVfxKind.Burning, BattleVfxKind.Electrified,
                         BattleVfxKind.Frozen, BattleVfxKind.Poisoned, BattleVfxKind.Radiated })
            {
                Assert.AreEqual(BattleVfxAnchor.Feet, BattleVfxRules.AnchorFor(k), k.ToString());
                Assert.IsTrue(BattleVfxRules.Persists(k), k.ToString());
                Assert.AreEqual("Prefabs/Effect/" + k, BattleVfxRules.PrefabPath(k));
            }
            Assert.IsNull(BattleVfxRules.PrefabPath(BattleVfxKind.None));
        }

        [Test]
        public void StatusSet_DedupsKeepsOrder_AndCaps()
        {
            var set = BattleVfxRules.StatusSet(new List<(string, string, string)>
            {
                ("Controll", "Bleeding", "Stunned"), ("Damage", "Burning", "Frozen"), ("Controll", "Bleeding", "Stunned"),
                ("Controll", "Bleeding", "Frozen"), ("Controll", "Bleeding", "Blinded")
            });
            CollectionAssert.AreEqual(new[] { BattleVfxKind.Electrified, BattleVfxKind.Burning }, set);
            Assert.AreEqual(0, BattleVfxRules.StatusSet(null).Count);
            Assert.AreEqual(0, BattleVfxRules.StatusSet(new List<(string, string, string)>()).Count, "expired statuses clear the set");
        }

        [Test]
        public void FeetAnchor_CentredJustAboveTheHpBar()
        {
            CardReadabilityRules.FeetAnchor(CardReadabilityRules.CardWidth, CardReadabilityRules.CardHeight,
                out float x, out float y);
            Assert.AreEqual(0f, x);
            float fromBottom = y + CardReadabilityRules.CardHeight * 0.5f;
            float hpTopFromBottom = CardReadabilityRules.CardHeight
                                    + CardReadabilityRules.HealthBarCenterY + CardReadabilityRules.HealthBarHeight * 0.5f;
            Assert.Greater(fromBottom, hpTopFromBottom, "feet sit above the HP bar");
            Assert.Less(fromBottom - hpTopFromBottom, 12f, "only slightly above");
            Assert.AreEqual(0.22f, CardReadabilityRules.FeetHeight, 1e-6f);
            // Hit edge stays on the side, upper half.
            CardReadabilityRules.HitAnchor(true, 140f, 200f, out float hx, out float hy);
            Assert.Greater(hx, 0f);
            Assert.Greater(hy, y);
        }

        [Test]
        public void GroundGlow_SoftEllipse_AndDistinctTints()
        {
            Assert.AreEqual(1f, BattleVfxRules.GroundGlowAlphaAt(0.5f, 0.5f), 1e-5f);
            Assert.AreEqual(0f, BattleVfxRules.GroundGlowAlphaAt(0f, 0.5f), 1e-5f);
            Assert.AreEqual(0f, BattleVfxRules.GroundGlowAlphaAt(1f, 1f), 1e-5f);
            Assert.Greater(BattleVfxRules.GroundGlowAlphaAt(0.6f, 0.5f), BattleVfxRules.GroundGlowAlphaAt(0.8f, 0.5f));
            var tints = new HashSet<string>();
            foreach (var k in new[] { BattleVfxKind.Bleeding, BattleVfxKind.Burning, BattleVfxKind.Electrified,
                         BattleVfxKind.Frozen, BattleVfxKind.Poisoned, BattleVfxKind.Radiated })
                tints.Add(BattleVfxRules.GroundGlowHex(k));
            Assert.AreEqual(6, tints.Count);
            Assert.Less(BattleVfxRules.GroundGlowAspect, 0.5f, "flat ellipse");
        }
    }
}
