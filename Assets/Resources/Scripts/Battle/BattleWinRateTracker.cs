using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Assets.Resources.Scripts.Battle.Domain;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.Props;
using Assets.Resources.Scripts.World.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.Battle
{
    /// <summary>
    /// Live win-rate backend for the battle HUD. BattleChrome should subscribe to
    /// <see cref="WinRateChanged"/> and read <see cref="CurrentWinRate"/>; this class
    /// does not touch visuals.
    /// </summary>
    public readonly struct BattleWinRateSnapshot
    {
        public readonly float AllyWinRate;
        public readonly float EnemyWinRate;
        public readonly float Delta;
        public readonly int AllyPercent;
        public readonly int EnemyPercent;
        public readonly int SampleCount;
        public readonly int TurnIndex;
        public readonly bool IsSwing;
        public readonly bool IsPriorEstimate;
        public readonly bool IsFinal;

        public BattleWinRateSnapshot(float rate, float delta, bool swing, bool prior, bool final, int samples, int turn)
        {
            AllyWinRate = rate;
            EnemyWinRate = 1f - rate;
            AllyPercent = Mathf.RoundToInt(rate * 100f);
            EnemyPercent = 100 - AllyPercent;
            Delta = delta;
            IsSwing = swing;
            IsPriorEstimate = prior;
            IsFinal = final;
            SampleCount = samples;
            TurnIndex = turn;
        }
    }

    public sealed class BattleWinRateTracker : MonoBehaviour
    {
        public static BattleWinRateTracker Instance { get; private set; }
        public BattleWinRateSnapshot CurrentWinRate { get; private set; }
        public event Action<BattleWinRateSnapshot> WinRateChanged;

        private readonly object gate = new object();
        private CancellationTokenSource cancellation;
        private Pending pending;
        private bool hasPending;
        private float previous;
        private int generation;
        private bool hasPublished;

        private struct Pending
        {
            public int Generation;
            public BattleSimulator.BatchReport Report;
            public float Prior;
            public int Turn;
        }

        public static BattleWinRateTracker Ensure(GameObject host)
        {
            if (host == null) return Instance;
            var tracker = host.GetComponent<BattleWinRateTracker>() ?? host.AddComponent<BattleWinRateTracker>();
            Instance = tracker;
            return tracker;
        }

        public static BattleSimulator.Fighter Snapshot(Card card, int slot)
        {
            if (card == null || card.cardEntity == null) return null;
            var e = card.cardEntity;
            var fighter = new BattleSimulator.Fighter
            {
                Id = string.IsNullOrEmpty(e.id) ? (card.isPlayerCard ? "P" : "E") + slot : e.id,
                IsPlayer = card.isPlayerCard,
                Slot = slot,
                MaxHp = Mathf.Max(1f, e.Health),
                Hp = card.IsAlive() ? Mathf.Max(0f, card.currentHealth) : 0f,
                Attack = e.Attack,
                Defense = e.Defense,
                Speed = e.Speed,
                Accuracy = e.Accuracy,
                Dodge = e.Dodge,
                Critical = e.Critical,
                CriticalDamage = e.CriticalDamage,
                DamageReduction = e.DamageReduction,
                Energy = card.currentEnergy,
                Role = string.IsNullOrEmpty(e.enemyProfileId) ? e.archetype.ToString() : e.enemyProfileId,
                EnemyPhaseIndex = e.enemyPhaseIndex,
                Phases = BuildPhases(e.enemyProfileId)
            };
            ApplyStatuses(card, fighter);
            return fighter;
        }

        public void NotifyBattleStarted(
            IReadOnlyList<BattleSimulator.Fighter> allies,
            IReadOnlyList<BattleSimulator.Fighter> enemies,
            long seed,
            int turnIndex = 0) =>
            PublishAndRoll(allies, enemies, seed, turnIndex);

        public void NotifyActionSettled(
            IReadOnlyList<BattleSimulator.Fighter> allies,
            IReadOnlyList<BattleSimulator.Fighter> enemies,
            long seed,
            int turnIndex) =>
            PublishAndRoll(allies, enemies, seed, turnIndex);

        public void NotifyBattleEnded(BattleOutcome outcome, int turnIndex)
        {
            Cancel();
            Publish(outcome == BattleOutcome.Victory ? 1f : 0f, 0, false, false, true, 0, turnIndex);
        }

        public void Cancel()
        {
            generation++;
            if (cancellation != null)
            {
                cancellation.Cancel();
                cancellation.Dispose();
                cancellation = null;
            }

            lock (gate)
                hasPending = false;
        }

        private void OnDisable() => Cancel();

        private void Update()
        {
            Pending next;
            lock (gate)
            {
                if (!hasPending) return;
                next = pending;
                hasPending = false;
            }

            if (next.Generation != generation || next.Report == null) return;
            var estimate = BattleWinRateEstimator.Combine(
                next.Prior, next.Report.Wins, next.Report.Fights, previous, false);
            Publish(estimate.Display, estimate.Delta, estimate.IsSwing, false, false, next.Report.Fights, next.Turn);
        }

        private void PublishAndRoll(
            IReadOnlyList<BattleSimulator.Fighter> allies,
            IReadOnlyList<BattleSimulator.Fighter> enemies,
            long seed,
            int turn)
        {
            Cancel();
            var g = generation;
            var prior = BattleWinRateEstimator.LanchesterPrior(allies, enemies);
            var display = BattleWinRateEstimator.ClampInProgress(prior);
            var delta = hasPublished ? display - previous : 0f;
            Publish(display, delta, false, true, false, 0, turn);

            var roundsLeft = Math.Max(0, BattleSimulator.DefaultMaxRounds - Math.Max(0, turn - 1));
            cancellation = new CancellationTokenSource();
            var token = cancellation.Token;
            var capturedAllies = BattleSimulator.CloneSide(allies, true, true);
            var capturedEnemies = BattleSimulator.CloneSide(enemies, false, true);
            Task.Run(
                    () => BattleSimulator.RunBatchFromState(
                        capturedAllies,
                        capturedEnemies,
                        BattleWinRateEstimator.DefaultSampleCount,
                        seed,
                        roundsLeft,
                        turn * 1000),
                    token)
                .ContinueWith(task =>
                {
                    if (task.IsCanceled || task.IsFaulted || token.IsCancellationRequested || g != generation)
                        return;
                    lock (gate)
                    {
                        pending = new Pending
                        {
                            Generation = g,
                            Report = task.Result,
                            Prior = prior,
                            Turn = turn
                        };
                        hasPending = true;
                    }
                }, TaskContinuationOptions.ExecuteSynchronously);
        }

        private void Publish(float rate, float delta, bool swing, bool prior, bool final, int samples, int turn)
        {
            previous = rate;
            hasPublished = !final;
            CurrentWinRate = new BattleWinRateSnapshot(rate, delta, swing, prior, final, samples, turn);
            WinRateChanged?.Invoke(CurrentWinRate);
        }

        private static void ApplyStatuses(Card card, BattleSimulator.Fighter fighter)
        {
            if (card.debuffManager?.currentDebuffs != null)
            {
                foreach (var debuff in card.debuffManager.currentDebuffs)
                {
                    if (debuff == null) continue;
                    bool burn = debuff.damageType == Status.DamageType.Burning
                        || (debuff.type == Status.DebuffType.Damage && debuff.damage > 0f);
                    if (burn && debuff.roundsRemaining > 0)
                    {
                        if (debuff.damage > fighter.BurnDamagePerRound)
                            fighter.BurnDamagePerRound = debuff.damage;
                        if (debuff.roundsRemaining > fighter.BurnRoundsRemaining)
                            fighter.BurnRoundsRemaining = debuff.roundsRemaining;
                    }

                    bool stun = debuff.controllType == Status.ControllType.Stunned
                        || debuff.type == Status.DebuffType.Controll;
                    if (stun && debuff.roundsRemaining > fighter.StunRoundsRemaining)
                        fighter.StunRoundsRemaining = debuff.roundsRemaining;
                }
            }

            if (card.buffManager?.currentBuffs == null) return;
            foreach (var buff in card.buffManager.currentBuffs)
            {
                if (buff != null && buff.healType == Status.HealType.Shield && buff.heal > 0f)
                    fighter.ShieldHp += buff.heal;
            }
        }

        private static List<BattleSimulator.Fighter.Phase> BuildPhases(string profileId)
        {
            if (string.IsNullOrEmpty(profileId)) return null;
            var profile = EnemyCatalog.Get(profileId);
            if (profile?.phases == null || profile.phases.Length < 2) return null;
            var list = new List<BattleSimulator.Fighter.Phase>(profile.phases.Length);
            foreach (var phase in profile.phases)
            {
                if (phase == null) continue;
                list.Add(new BattleSimulator.Fighter.Phase
                {
                    LeaveAtHpRatio = phase.leaveAtHpRatio,
                    MaxHp = phase.health,
                    Attack = phase.attack,
                    Defense = phase.defense,
                    Speed = phase.speed
                });
            }

            return list.Count >= 2 ? list : null;
        }
    }
}
