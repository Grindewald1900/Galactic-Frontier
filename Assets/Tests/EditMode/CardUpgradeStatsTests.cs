using System;
using System.IO;
using System.Reflection;
using Assets.Resources.Scripts.Progression.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    /// <summary>
    /// Upgrading a card (energy-rank ascend, or a combat level-up) must change its panel stats and power.
    /// CardEntity lives in Assembly-CSharp, which test asmdefs cannot reference, so it is driven by reflection.
    /// </summary>
    public class CardUpgradeStatsTests
    {
        private const string CardEntityTypeName = "Assets.Resources.Scripts.Entity.CardEntity";

        private sealed class Snapshot
        {
            public float Attack;
            public float Defense;
            public float Health;
            public float Power;
            public int Level;
        }

        private static Type CardEntityType()
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = asm.GetType(CardEntityTypeName, false);
                if (type != null) return type;
            }

            // The standalone harness references Assembly-CSharp but may not load it until a
            // reflected type is requested. Unity's test runner already has it loaded.
            var candidate = Path.Combine(AppContext.BaseDirectory, "Assembly-CSharp.dll");
            if (File.Exists(candidate))
            {
                var asm = Assembly.LoadFrom(candidate);
                var type = asm.GetType(CardEntityTypeName, false);
                if (type != null) return type;
            }

            Assert.Fail("CardEntity type not loaded (Assembly-CSharp missing).");
            return null;
        }

        private static object NewCard(int level, EnergyRank rank)
        {
            var type = CardEntityType();
            object card;
            try
            {
                card = Activator.CreateInstance(type);
            }
            catch (TargetInvocationException ex)
            {
                throw ex.InnerException ?? ex;
            }
            type.GetProperty("EnergyRank").SetValue(card, rank);
            type.GetMethod("SetLevel").Invoke(card, new object[] { level });
            type.GetMethod("RefreshBaseAttributes").Invoke(card, null);
            return card;
        }

        private static float Call(object card, string method) =>
            (float)card.GetType().GetMethod(method, Type.EmptyTypes).Invoke(card, null);

        private static Snapshot Read(object card)
        {
            var type = card.GetType();
            return new Snapshot
            {
                Attack = Call(card, "GetPanelAttack"),
                Defense = Call(card, "GetPanelDefense"),
                Health = Call(card, "GetPanelHealth"),
                Power = (float)type.GetField("power").GetValue(card),
                Level = (int)type.GetProperty("Level").GetValue(card)
            };
        }

        /// <summary>Post-payment step ProgressionService.TryAscendEnergyRank runs.</summary>
        private static void Ascend(object card, EnergyRank to)
        {
            card.GetType().GetMethod("ApplyRankAscension").Invoke(card, new object[] { to });
        }

        [Test]
        public void RankAscend_RaisesAtkDefHpAndPower()
        {
            var card = NewCard(10, EnergyRank.F);
            var before = Read(card);

            Ascend(card, EnergyRank.E);
            var after = Read(card);

            Assert.Greater(after.Attack, before.Attack, "ATK unchanged after F->E ascend");
            Assert.Greater(after.Defense, before.Defense, "DEF unchanged after F->E ascend");
            Assert.Greater(after.Health, before.Health, "HP unchanged after F->E ascend");
            Assert.Greater(after.Power, before.Power, "power unchanged after F->E ascend");
            // Design 19 §6.8: E attrMul = 1.04 over F at the same combat level.
            Assert.AreEqual(before.Level, after.Level);
            Assert.AreEqual(before.Attack * 1.04f, after.Attack, 0.01f);
            Assert.AreEqual(before.Defense * 1.04f, after.Defense, 0.01f);
            Assert.AreEqual(before.Health * 1.04f, after.Health, 0.05f);
        }

        [Test]
        public void RankAscend_FreshReadIsNotStale()
        {
            var card = NewCard(10, EnergyRank.F);
            var powerBefore = Read(card).Power;

            card.GetType().GetProperty("EnergyRank").SetValue(card, EnergyRank.E);
            var first = Read(card);
            var second = Read(card);

            Assert.Greater(first.Power, powerBefore, "cached power not recomputed on rank change");
            Assert.AreEqual(first.Attack, second.Attack);
            Assert.AreEqual(first.Power, second.Power);
        }

        [Test]
        public void RankAscend_EveryStepIncreasesStats()
        {
            var card = NewCard(10, EnergyRank.F);
            var previous = Read(card);
            foreach (var rank in new[] { EnergyRank.E, EnergyRank.D, EnergyRank.C, EnergyRank.B, EnergyRank.A, EnergyRank.S })
            {
                Ascend(card, rank);
                var now = Read(card);
                Assert.Greater(now.Attack, previous.Attack, $"ATK did not grow at {rank}");
                Assert.Greater(now.Power, previous.Power, $"power did not grow at {rank}");
                previous = now;
            }
        }

        [Test]
        public void CombatLevelUp_RaisesAtkDefHpAndPower()
        {
            var card = NewCard(3, EnergyRank.F);
            var before = Read(card);
            var type = card.GetType();
            var toNext = ProgressionRules.CombatExpToNext(before.Level);

            type.GetMethod("AddExperience").Invoke(card, new object[] { toNext });
            var after = Read(card);

            Assert.AreEqual(before.Level + 1, after.Level);
            Assert.Greater(after.Attack, before.Attack, "ATK unchanged after level-up");
            Assert.Greater(after.Defense, before.Defense, "DEF unchanged after level-up");
            Assert.Greater(after.Health, before.Health, "HP unchanged after level-up");
            Assert.Greater(after.Power, before.Power, "power unchanged after level-up");
        }

        [Test]
        public void CombatLevelUp_DuringBattle_RaisesLiveStats()
        {
            // BattleController/BackgroundBattleHost run on a deep-copied battle entity. The
            // persistent card can level while the battle copy is still on the board, so the
            // copy must receive the progression refresh immediately.
            var persistent = NewCard(3, EnergyRank.F);
            var battleCopy = NewCard(3, EnergyRank.F);
            var before = Read(battleCopy);
            var cardType = persistent.GetType();
            var toNext = ProgressionRules.CombatExpToNext(before.Level);

            cardType.GetMethod("AddExperience").Invoke(persistent, new object[] { toNext });
            var sync = cardType.GetMethod("ApplyProgressionFrom");
            Assert.IsNotNull(sync, "live battle entity has no progression refresh path");
            sync.Invoke(battleCopy, new[] { persistent });

            var after = Read(battleCopy);
            Assert.AreEqual(before.Level + 1, after.Level);
            Assert.Greater(after.Attack, before.Attack, "in-battle ATK unchanged after level-up");
            Assert.Greater(after.Health, before.Health, "in-battle HP unchanged after level-up");
            Assert.Greater(after.Power, before.Power, "in-battle power unchanged after level-up");
        }
    }
}
