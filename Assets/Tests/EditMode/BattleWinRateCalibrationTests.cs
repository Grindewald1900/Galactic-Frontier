using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Battle.Domain;
using Assets.Resources.Scripts.World.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class BattleWinRateCalibrationTests
    {
        private static BattleSimulator.Fighter Unit(string id, bool player, float hp = 100, float atk = 20) =>
            BattleSimulator.FromStats(id, player, 0, hp, atk, 5, 10, 0.8f, 0.1f, 0.1f, 1.2f);

        [Test]
        public void CloneState_PreservesTransientFields_AndDefaultResets()
        {
            var f = Unit("p", true);
            f.Hp = 31;
            f.Energy = 70;
            f.BurnDamagePerRound = 4;
            f.BurnRoundsRemaining = 2;
            f.StunRoundsRemaining = 1;
            f.ShieldHp = 9;
            f.EnemyPhaseIndex = 1;
            var kept = BattleSimulator.CloneSide(new[] { f }, true, true)[0];
            Assert.AreEqual(31, kept.Hp);
            Assert.AreEqual(70, kept.Energy);
            Assert.AreEqual(4, kept.BurnDamagePerRound);
            Assert.AreEqual(2, kept.BurnRoundsRemaining);
            Assert.AreEqual(1, kept.StunRoundsRemaining);
            Assert.AreEqual(9, kept.ShieldHp);
            Assert.AreEqual(1, kept.EnemyPhaseIndex);
            var reset = BattleSimulator.CloneSide(new[] { f }, true)[0];
            Assert.AreEqual(100, reset.Hp);
            Assert.AreEqual(0, reset.Energy);
            Assert.AreEqual(0, reset.ShieldHp);
        }

        [Test]
        public void RunFromState_ZeroRoundsTimesOut_AndDeadSideShortCircuits()
        {
            var p = Unit("p", true);
            var e = Unit("e", false);
            Assert.AreEqual(BattleOutcome.Defeat, BattleSimulator.RunFromState(new[] { p }, new[] { e }, 3, 0).Outcome);
            e.Hp = 0;
            Assert.AreEqual(BattleOutcome.Victory, BattleSimulator.RunFromState(new[] { p }, new[] { e }, 3, 4).Outcome);
        }

        [Test]
        public void RunFromState_AdvancesBossPhaseAndRefillsHp()
        {
            var p = Unit("p", true, hp: 100, atk: 80);
            var boss = Unit("boss", false, hp: 20, atk: 1);
            boss.MaxHp = 20;
            boss.Hp = 1f;
            boss.EnemyPhaseIndex = 0;
            boss.Phases = new List<BattleSimulator.Fighter.Phase>
            {
                new BattleSimulator.Fighter.Phase { LeaveAtHpRatio = 0f, MaxHp = 20, Attack = 1, Defense = 1, Speed = 5 },
                new BattleSimulator.Fighter.Phase { LeaveAtHpRatio = 0f, MaxHp = 80, Attack = 1, Defense = 8, Speed = 5 }
            };
            // A lethal hit on phase 1 should refill 80 HP, so the fight lasts more than one round.
            var result = BattleSimulator.RunFromState(new[] { p }, new[] { boss }, 7, 5);
            Assert.GreaterOrEqual(result.Rounds, 2);
        }

        [Test]
        public void WinRateMath_EdgesPosteriorSmoothingClampAndSwing()
        {
            var p = Unit("p", true, atk: 0);
            var e = Unit("e", false, atk: 0);
            // Both sides alive with zero DPS: uninformative prior (epsilon / explicit edge).
            Assert.AreEqual(0.5f, BattleWinRateEstimator.LanchesterPrior(new[] { p }, new[] { e }), 0.001f);
            e.Hp = 0;
            Assert.AreEqual(1f, BattleWinRateEstimator.LanchesterPrior(new[] { p }, new[] { e }));
            p.Hp = 0;
            e.Hp = 100;
            Assert.AreEqual(0f, BattleWinRateEstimator.LanchesterPrior(new[] { p }, new[] { e }));
            var estimate = BattleWinRateEstimator.Combine(0.8f, 128, 128, 0.5f, false);
            Assert.AreEqual(129f / 130f, (estimate.Display - 0.5f * 0.6f) / 0.4f, 0.001f);
            Assert.GreaterOrEqual(estimate.Display, BattleWinRateEstimator.MinInProgress);
            Assert.LessOrEqual(estimate.Display, BattleWinRateEstimator.MaxInProgress);
            Assert.IsTrue(BattleWinRateEstimator.Combine(0.99f, 256, 256, 0.5f, false).IsSwing);
            Assert.IsFalse(BattleWinRateEstimator.Combine(0.5f, 10, 20, 0.5f, false).IsSwing);
            Assert.AreEqual(1f, BattleWinRateEstimator.Combine(1f, 1, 1, 0.5f, true).Display);
            Assert.AreEqual(0f, BattleWinRateEstimator.Combine(0f, 0, 1, 0.5f, true).Display);
            Assert.AreEqual(0.01f, BattleWinRateEstimator.ClampInProgress(0f), 0.0001f);
            Assert.AreEqual(0.99f, BattleWinRateEstimator.ClampInProgress(1f), 0.0001f);
        }

        [Test]
        public void Calibration_TwoThousandFights_BrierBelowNaiveAndReliable()
        {
            var encounters = new[] { "enc_outer_main", "enc_outer_boss" };
            const int fights = 2000;
            const int rollouts = 64;
            foreach (var encounterId in encounters)
            {
                var enemies = EncounterBattleSim.BuildEnemies(encounterId);
                Assert.IsNotEmpty(enemies, encounterId);
                var rec = EncounterBattleSim.RecommendedPlayerPower(encounterId);
                var slots = Math.Min(5, Math.Max(1, enemies.Count));
                var players = BattleSimulator.PartyFromPowerBudget(rec, slots);
                var preds = new float[fights];
                var outcomes = new float[fights];
                for (var i = 0; i < fights; i++)
                {
                    var prior = BattleWinRateEstimator.LanchesterPrior(players, enemies);
                    var batch = BattleSimulator.RunBatchFromState(
                        players, enemies, rollouts, 50_000 + i, BattleSimulator.DefaultMaxRounds, 0);
                    var predicted = (batch.Wins + 1f) / (batch.Fights + 2f);
                    var display = BattleWinRateEstimator.Combine(prior, batch.Wins, batch.Fights, prior, false).Display;
                    var actual = BattleSimulator.RunOne(
                        players, enemies, BattleRng.DeriveFightSeed(1000, i));
                    preds[i] = predicted;
                    outcomes[i] = actual.Outcome == BattleOutcome.Victory ? 1f : 0f;
                }

                double brier = 0;
                for (var i = 0; i < fights; i++)
                {
                    var err = preds[i] - outcomes[i];
                    brier += err * err;
                }

                brier /= fights;
                TestContext.WriteLine("{0} posteriorBrier={1:0.0000} k={2} fights={3} rollouts={4}",
                    encounterId, brier, BattleWinRateEstimator.LanchesterExponent, fights, rollouts);
                // A 50/50 naive predictor scores 0.25. One-sided fights should beat 0.18;
                // even fights are limited by outcome entropy p*(1-p), so allow a small margin over that floor.
                var pBar = 0.0;
                for (var i = 0; i < fights; i++) pBar += outcomes[i];
                pBar /= fights;
                var entropyFloor = pBar * (1.0 - pBar);
                Assert.Less(brier, 0.25, encounterId + " Brier=" + brier.ToString("0.0000"));
                Assert.Less(brier, Math.Max(0.18, entropyFloor + 0.02),
                    encounterId + " Brier=" + brier.ToString("0.0000") + " entropyFloor=" + entropyFloor.ToString("0.0000"));

                for (var bin = 0; bin < 10; bin++)
                {
                    int count = 0, wins = 0;
                    var lo = bin / 10f;
                    var hi = (bin + 1) / 10f;
                    float predSum = 0f;
                    for (var i = 0; i < fights; i++)
                    {
                        bool inBin = bin == 9
                            ? preds[i] >= lo && preds[i] <= 1f
                            : preds[i] >= lo && preds[i] < hi;
                        if (!inBin) continue;
                        count++;
                        predSum += preds[i];
                        wins += outcomes[i] > 0.5f ? 1 : 0;
                    }

                    if (count < 40) continue;
                    var observed = wins / (float)count;
                    var meanPred = predSum / count;
                    TestContext.WriteLine("{0} bin {1:0.00}-{2:0.00} n={3} predicted={4:0.00} observed={5:0.00}",
                        encounterId, lo, hi, count, meanPred, observed);
                    Assert.That(observed, Is.EqualTo(meanPred).Within(0.15f),
                        encounterId + " bin " + lo.ToString("0.0") + " observed=" + observed.ToString("0.00") + " predicted=" + meanPred.ToString("0.00") + " n=" + count);
                }
            }
        }
    }
}
