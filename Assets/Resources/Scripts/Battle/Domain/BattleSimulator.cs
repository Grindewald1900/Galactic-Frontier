using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Assets.Resources.Scripts.Battle.Domain
{
    /// <summary>
    /// Headless auto-battle resolver for balance (EditMode / CLI). Mirrors BackgroundBattleHost
    /// initiative + CombatMath, without Unity presentation.
    /// </summary>
    public static class BattleSimulator
    {
        public const int DefaultMaxRounds = 15;
        public const float EnergyPerTurn = 30f;
        public const float MaxEnergy = 100f;
        public const float SpecialMultiplier = 1.5f;

        /// <summary>Approx Asra burn on player specials: DoT share of ATK for <see cref="BurnRoundsOnHit"/> rounds.</summary>
        public const float BurnDamageShare = 0.12f;
        /// <summary>Enemy burn kits are muted so role flavor does not invert the power budget.</summary>
        public const float EnemyBurnDamageShare = 0.07f;
        public const int BurnRoundsOnHit = 3;
        /// <summary>Approx Magki stun: player specials skip the target's next action at this rate.</summary>
        public const float StunOnSpecialChance = 0.22f;
        /// <summary>Enemy Guard stun chance (lower than player Magki proxy).</summary>
        public const float EnemyStunOnSpecialChance = 0.10f;
        /// <summary>Guard special: grant self shield equal to this share of MaxHp.</summary>
        public const float ShieldOnSpecialShare = 0.10f;

        public sealed class Fighter
        {
            public sealed class Phase
            {
                public float LeaveAtHpRatio;
                public float MaxHp;
                public float Attack;
                public float Defense;
                public float Speed;
            }
            public string Id;
            public bool IsPlayer;
            public int Slot;
            public float MaxHp;
            public float Hp;
            public float Attack;
            public float Defense;
            public float Speed;
            public float Accuracy;
            public float Dodge;
            public float Critical;
            public float CriticalDamage;
            public float DamageReduction;
            public float Energy;
            public float DamageDealt;
            public float DamageTaken;
            /// <summary>Per-round burn damage remaining (skill approximation).</summary>
            public float BurnDamagePerRound;
            public int BurnRoundsRemaining;
            public int StunRoundsRemaining;
            /// <summary>Absorb pool from Guard specials (shield approximation).</summary>
            public float ShieldHp;
            /// <summary>Optional role tag (Guard/Hunter/…) for enemy skill approximation.</summary>
            public string Role = "";
            public int EnemyPhaseIndex;
            public List<Phase> Phases;
        }

        public sealed class FightResult
        {
            public BattleOutcome Outcome;
            public int Rounds;
            public float PlayerDamageDealt;
            public float EnemyDamageDealt;
            public long Seed;
        }

        public sealed class BatchReport
        {
            public int Fights;
            public int Wins;
            public int Losses;
            public float WinRate;
            public float AvgRounds;
            public float AvgPlayerDamage;
            public float AvgEnemyDamage;
            public float P10PlayerDamage;
            public float P50PlayerDamage;
            public float P90PlayerDamage;
            public readonly List<FightResult> Samples = new List<FightResult>();
            public string Csv;
            public string Markdown;
        }

        /// <summary>
        /// Builds a player party whose total power approximates <paramref name="totalPower"/>.
        /// Stats scale from the Lv1 naked baseline (power 242); member count auto-fits 1–5
        /// unless <paramref name="count"/> is set (&gt;0).
        /// </summary>
        public static List<Fighter> PartyFromPowerBudget(int totalPower, int count = 0)
        {
            const float refPower = 242f;
            if (totalPower < 50) totalPower = 50;
            if (count <= 0)
            {
                count = (int)Math.Round(totalPower / refPower);
                if (count < 1) count = 1;
                if (count > 5) count = 5;
            }

            var share = totalPower / (float)count;
            var scale = share / refPower;
            var list = new List<Fighter>(count);
            for (var i = 0; i < count; i++)
            {
                var hp = 100f * scale;
                var atk = 10f * scale;
                var def = 10f * scale;
                list.Add(new Fighter
                {
                    Id = "P" + i,
                    IsPlayer = true,
                    Slot = i,
                    MaxHp = hp,
                    Hp = hp,
                    Attack = atk,
                    Defense = def,
                    Speed = 30f,
                    Accuracy = 0.8f,
                    Dodge = 0.1f,
                    Critical = 0.1f,
                    CriticalDamage = 1.2f,
                    DamageReduction = 0f,
                    Energy = 0f
                });
            }

            return list;
        }

        public static Fighter FromStats(
            string id, bool isPlayer, int slot,
            float hp, float attack, float defense, float speed,
            float accuracy, float dodge, float critical, float criticalDamage,
            float damageReduction = 0f, string role = "")
        {
            return new Fighter
            {
                Id = id ?? (isPlayer ? "P" : "E") + slot,
                IsPlayer = isPlayer,
                Slot = slot,
                MaxHp = hp,
                Hp = hp,
                Attack = attack,
                Defense = defense,
                Speed = speed,
                Accuracy = accuracy,
                Dodge = dodge,
                Critical = critical,
                CriticalDamage = criticalDamage,
                DamageReduction = damageReduction,
                Energy = 0f,
                Role = role ?? ""
            };
        }

        public static FightResult RunOne(
            IReadOnlyList<Fighter> players,
            IReadOnlyList<Fighter> enemies,
            long seed,
            int maxRounds = DefaultMaxRounds)
        {
            var pSide = CloneSide(players, true);
            var eSide = CloneSide(enemies, false);
            return RunCloned(pSide, eSide, seed, maxRounds);
        }

        public static FightResult RunFromState(IReadOnlyList<Fighter> players, IReadOnlyList<Fighter> enemies, long seed, int roundsLeft)
        {
            return RunCloned(CloneSide(players, true, true), CloneSide(enemies, false, true), seed, Math.Max(0, roundsLeft));
        }

        private static FightResult RunCloned(List<Fighter> pSide, List<Fighter> eSide, long seed, int maxRounds)
        {
            var rng = new BattleRng(seed);
            var rounds = 0;

            while (true)
            {
                rounds++;
                if (rounds > maxRounds)
                {
                    return Finish(BattleOutcomeRules.Resolve(AnyAlive(pSide), AnyAlive(eSide), true),
                        rounds, pSide, eSide, seed);
                }

                TickBurns(pSide, eSide);
                if (!AnyAlive(pSide) || !AnyAlive(eSide))
                    return Finish(BattleOutcomeRules.Resolve(AnyAlive(pSide), AnyAlive(eSide), false),
                        rounds, pSide, eSide, seed);

                var order = BuildOrder(pSide, eSide);
                foreach (var actor in order)
                {
                    if (actor.Hp <= 0f) continue;
                    if (actor.StunRoundsRemaining > 0)
                    {
                        actor.StunRoundsRemaining--;
                        continue;
                    }

                    var foes = actor.IsPlayer ? eSide : pSide;
                    var target = PickLowestHp(foes);
                    if (target == null)
                        return Finish(BattleOutcomeRules.Resolve(AnyAlive(pSide), AnyAlive(eSide), false),
                            rounds, pSide, eSide, seed);

                    float mul = 1f;
                    var special = false;
                    if (actor.Energy >= MaxEnergy)
                    {
                        mul = SpecialMultiplier;
                        actor.Energy = 0f;
                        special = true;
                    }
                    else
                    {
                        actor.Energy = Math.Min(MaxEnergy, actor.Energy + EnergyPerTurn);
                    }

                    var roll = CombatMath.ResolveAttack(
                        actor.Accuracy,
                        target.Dodge,
                        actor.Critical,
                        actor.CriticalDamage,
                        actor.Attack,
                        target.Defense,
                        target.DamageReduction,
                        mul,
                        rng);
                    if (special)
                        ApplySpecialSelfEffects(actor);

                    if (roll.Hit)
                    {
                        var dmg = ApplyDamageThroughShield(target, roll.Damage);
                        actor.DamageDealt += dmg;
                        target.DamageTaken += dmg;

                        // Specials only: burn / stun for both sides (role-flavored for enemies).
                        if (special)
                            ApplySpecialOnHit(actor, target, rng);
                        TryAdvancePhase(target);
                    }

                    if (!AnyAlive(pSide) || !AnyAlive(eSide))
                        return Finish(BattleOutcomeRules.Resolve(AnyAlive(pSide), AnyAlive(eSide), false),
                            rounds, pSide, eSide, seed);
                }
            }
        }

        private static void ApplySpecialSelfEffects(Fighter actor)
        {
            if (actor == null) return;
            // Player Magki proxy: light absorb on every player special.
            // Enemy Guard role (or boss Guard phase): absorb shield on special.
            var playerShield = actor.IsPlayer;
            var enemyGuard = !actor.IsPlayer && IsGuardRole(actor.Role);
            if (!playerShield && !enemyGuard) return;
            var share = playerShield ? ShieldOnSpecialShare * 0.75f : ShieldOnSpecialShare;
            var grant = actor.MaxHp * share;
            if (grant > actor.ShieldHp)
                actor.ShieldHp = grant;
        }

        private static bool IsGuardRole(string role) =>
            !string.IsNullOrEmpty(role) && (
                role.Equals("Guard", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("Tank", StringComparison.OrdinalIgnoreCase));

        private static bool IsBurnRole(string role) =>
            !string.IsNullOrEmpty(role) && (
                role.Equals("Striker", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("Raider", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("Hunter", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("Assassin", StringComparison.OrdinalIgnoreCase));

        private static void ApplySpecialOnHit(Fighter actor, Fighter target, BattleRng rng)
        {
            if (actor == null || target == null) return;

            // Players: always approx Asra burn + Magki stun on special.
            // Enemies: muted burn on striker kits; muted stun on Guard role only.
            var applyBurn = actor.IsPlayer || IsBurnRole(actor.Role);
            var applyStun = actor.IsPlayer || IsGuardRole(actor.Role);

            if (applyBurn)
            {
                var share = actor.IsPlayer ? BurnDamageShare : EnemyBurnDamageShare;
                var burnTick = actor.Attack * share;
                if (burnTick > target.BurnDamagePerRound)
                    target.BurnDamagePerRound = burnTick;
                target.BurnRoundsRemaining = BurnRoundsOnHit;
            }

            var stunChance = actor.IsPlayer ? StunOnSpecialChance : EnemyStunOnSpecialChance;
            if (applyStun && rng.Value < stunChance)
                target.StunRoundsRemaining = Math.Max(target.StunRoundsRemaining, 1);
        }

        /// <returns>Damage that actually left the shield/HP pool (for dealt/taken stats).</returns>
        private static float ApplyDamageThroughShield(Fighter target, float raw)
        {
            if (target == null || raw <= 0f) return 0f;
            var remaining = raw;
            if (target.ShieldHp > 0f)
            {
                var absorbed = Math.Min(target.ShieldHp, remaining);
                target.ShieldHp -= absorbed;
                remaining -= absorbed;
            }

            if (remaining > 0f)
                target.Hp = Math.Max(0f, target.Hp - remaining);
            return raw;
        }

        private static void TickBurns(List<Fighter> players, List<Fighter> enemies)
        {
            TickBurnSide(players);
            TickBurnSide(enemies);
            foreach (var f in players) TryAdvancePhase(f);
            foreach (var f in enemies) TryAdvancePhase(f);
        }

        private static void TickBurnSide(List<Fighter> side)
        {
            foreach (var f in side)
            {
                if (f == null || f.Hp <= 0f) continue;
                if (f.BurnRoundsRemaining <= 0 || f.BurnDamagePerRound <= 0f) continue;
                var dmg = f.BurnDamagePerRound;
                f.Hp = Math.Max(0f, f.Hp - dmg);
                f.DamageTaken += dmg;
                f.BurnRoundsRemaining--;
                if (f.BurnRoundsRemaining <= 0)
                    f.BurnDamagePerRound = 0f;
            }
        }

        public static BatchReport RunBatch(
            IReadOnlyList<Fighter> players,
            IReadOnlyList<Fighter> enemies,
            int fights,
            long baseSeed = 42,
            int maxRounds = DefaultMaxRounds)
        {
            if (fights < 1) fights = 1;
            if (fights > 2000) fights = 2000;

            var report = new BatchReport { Fights = fights };
            var playerDmgs = new List<float>(fights);
            double roundSum = 0;
            double pDmgSum = 0;
            double eDmgSum = 0;

            for (var i = 0; i < fights; i++)
            {
                var seed = BattleRng.DeriveFightSeed(baseSeed, i);
                var result = RunOne(players, enemies, seed, maxRounds);
                report.Samples.Add(result);
                if (result.Outcome == BattleOutcome.Victory) report.Wins++;
                else report.Losses++;
                roundSum += result.Rounds;
                pDmgSum += result.PlayerDamageDealt;
                eDmgSum += result.EnemyDamageDealt;
                playerDmgs.Add(result.PlayerDamageDealt);
            }

            report.WinRate = report.Wins / (float)fights;
            report.AvgRounds = (float)(roundSum / fights);
            report.AvgPlayerDamage = (float)(pDmgSum / fights);
            report.AvgEnemyDamage = (float)(eDmgSum / fights);
            playerDmgs.Sort();
            report.P10PlayerDamage = Percentile(playerDmgs, 0.10f);
            report.P50PlayerDamage = Percentile(playerDmgs, 0.50f);
            report.P90PlayerDamage = Percentile(playerDmgs, 0.90f);
            report.Csv = ToCsv(report);
            report.Markdown = ToMarkdown(report);
            return report;
        }

        public static BatchReport RunBatchFromState(IReadOnlyList<Fighter> players, IReadOnlyList<Fighter> enemies, int fights, long baseSeed = 42, int roundsLeft = DefaultMaxRounds, int startIndex = 0)
        {
            if (fights < 1) fights = 1;
            if (fights > 2000) fights = 2000;
            var report = new BatchReport { Fights = fights };
            for (var i = 0; i < fights; i++)
            {
                var result = RunFromState(players, enemies, BattleRng.DeriveFightSeed(baseSeed, startIndex + i), roundsLeft);
                report.Samples.Add(result);
                if (result.Outcome == BattleOutcome.Victory) report.Wins++; else report.Losses++;
            }
            report.WinRate = report.Wins / (float)fights;
            return report;
        }

        private static FightResult Finish(
            BattleOutcome outcome, int rounds,
            List<Fighter> players, List<Fighter> enemies, long seed)
        {
            float pDmg = 0f, eDmg = 0f;
            foreach (var f in players) pDmg += f.DamageDealt;
            foreach (var f in enemies) eDmg += f.DamageDealt;
            return new FightResult
            {
                Outcome = outcome,
                Rounds = rounds,
                PlayerDamageDealt = pDmg,
                EnemyDamageDealt = eDmg,
                Seed = seed
            };
        }

        public static List<Fighter> CloneSide(IReadOnlyList<Fighter> src, bool isPlayer, bool preserveState = false)
        {
            var list = new List<Fighter>(src.Count);
            foreach (var f in src)
            {
                if (f == null) continue;
                list.Add(new Fighter
                {
                    Id = f.Id,
                    IsPlayer = isPlayer,
                    Slot = f.Slot,
                    MaxHp = f.MaxHp,
                    Hp = preserveState ? f.Hp : f.MaxHp,
                    Attack = f.Attack,
                    Defense = f.Defense,
                    Speed = f.Speed,
                    Accuracy = f.Accuracy,
                    Dodge = f.Dodge,
                    Critical = f.Critical,
                    CriticalDamage = f.CriticalDamage,
                    DamageReduction = f.DamageReduction,
                    Energy = preserveState ? f.Energy : 0f,
                    BurnDamagePerRound = preserveState ? f.BurnDamagePerRound : 0f,
                    BurnRoundsRemaining = preserveState ? f.BurnRoundsRemaining : 0,
                    StunRoundsRemaining = preserveState ? f.StunRoundsRemaining : 0,
                    ShieldHp = preserveState ? f.ShieldHp : 0f,
                    Role = f.Role ?? "",
                    EnemyPhaseIndex = f.EnemyPhaseIndex,
                    Phases = ClonePhases(f.Phases)
                });
            }

            return list;
        }

        private static List<Fighter.Phase> ClonePhases(List<Fighter.Phase> phases)
        {
            if (phases == null) return null;
            var result = new List<Fighter.Phase>(phases.Count);
            foreach (var p in phases) result.Add(new Fighter.Phase { LeaveAtHpRatio = p.LeaveAtHpRatio, MaxHp = p.MaxHp, Attack = p.Attack, Defense = p.Defense, Speed = p.Speed });
            return result;
        }

        private static void TryAdvancePhase(Fighter fighter)
        {
            if (fighter == null || fighter.Phases == null || fighter.EnemyPhaseIndex < 0 || fighter.EnemyPhaseIndex >= fighter.Phases.Count - 1) return;
            var current = fighter.Phases[fighter.EnemyPhaseIndex];
            if (current == null || fighter.MaxHp <= 0f) return;
            var ratio = current.LeaveAtHpRatio;
            bool shouldLeave = ratio <= 0f ? fighter.Hp <= 0.01f : fighter.Hp / fighter.MaxHp <= ratio;
            if (!shouldLeave) return;
            var next = fighter.Phases[++fighter.EnemyPhaseIndex];
            if (next == null) return;
            fighter.MaxHp = next.MaxHp;
            fighter.Hp = next.MaxHp;
            fighter.Attack = next.Attack;
            fighter.Defense = next.Defense;
            fighter.Speed = next.Speed;
        }

        private static bool AnyAlive(List<Fighter> side)
        {
            foreach (var f in side)
                if (f != null && f.Hp > 0f) return true;
            return false;
        }

        private static Fighter PickLowestHp(List<Fighter> foes)
        {
            Fighter best = null;
            foreach (var f in foes)
            {
                if (f == null || f.Hp <= 0f) continue;
                if (best == null || f.Hp < best.Hp || (Math.Abs(f.Hp - best.Hp) < 0.01f && f.Slot < best.Slot))
                    best = f;
            }

            return best;
        }

        private static List<Fighter> BuildOrder(List<Fighter> players, List<Fighter> enemies)
        {
            var all = new List<Fighter>();
            all.AddRange(players);
            all.AddRange(enemies);
            all.Sort((a, b) =>
            {
                var cmp = b.Speed.CompareTo(a.Speed);
                if (cmp != 0) return cmp;
                if (a.IsPlayer != b.IsPlayer) return a.IsPlayer ? -1 : 1;
                return a.Slot.CompareTo(b.Slot);
            });
            return all;
        }

        private static float Percentile(List<float> sorted, float p)
        {
            if (sorted == null || sorted.Count == 0) return 0f;
            var idx = (int)Math.Round((sorted.Count - 1) * p);
            if (idx < 0) idx = 0;
            if (idx >= sorted.Count) idx = sorted.Count - 1;
            return sorted[idx];
        }

        private static string ToCsv(BatchReport r)
        {
            var sb = new StringBuilder();
            sb.AppendLine("fight,outcome,rounds,playerDamage,enemyDamage,seed");
            for (var i = 0; i < r.Samples.Count; i++)
            {
                var s = r.Samples[i];
                sb.Append(i).Append(',')
                    .Append(s.Outcome).Append(',')
                    .Append(s.Rounds).Append(',')
                    .Append(s.PlayerDamageDealt.ToString("0.##", CultureInfo.InvariantCulture)).Append(',')
                    .Append(s.EnemyDamageDealt.ToString("0.##", CultureInfo.InvariantCulture)).Append(',')
                    .Append(s.Seed).AppendLine();
            }

            return sb.ToString();
        }

        private static string ToMarkdown(BatchReport r)
        {
            var sb = new StringBuilder();
            sb.AppendLine("| Metric | Value |");
            sb.AppendLine("| --- | ---: |");
            sb.Append("| Fights | ").Append(r.Fights).AppendLine(" |");
            sb.Append("| Wins | ").Append(r.Wins).AppendLine(" |");
            sb.Append("| Win rate | ").Append((r.WinRate * 100f).ToString("0.0", CultureInfo.InvariantCulture)).AppendLine("% |");
            sb.Append("| Avg rounds | ").Append(r.AvgRounds.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine(" |");
            sb.Append("| Avg player dmg | ").Append(r.AvgPlayerDamage.ToString("0.0", CultureInfo.InvariantCulture)).AppendLine(" |");
            sb.Append("| Avg enemy dmg | ").Append(r.AvgEnemyDamage.ToString("0.0", CultureInfo.InvariantCulture)).AppendLine(" |");
            sb.Append("| Player dmg P10/P50/P90 | ")
                .Append(r.P10PlayerDamage.ToString("0.0", CultureInfo.InvariantCulture)).Append(" / ")
                .Append(r.P50PlayerDamage.ToString("0.0", CultureInfo.InvariantCulture)).Append(" / ")
                .Append(r.P90PlayerDamage.ToString("0.0", CultureInfo.InvariantCulture)).AppendLine(" |");
            return sb.ToString();
        }
    }
}
