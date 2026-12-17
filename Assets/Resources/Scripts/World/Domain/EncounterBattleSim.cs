using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Assets.Resources.Scripts.Battle.Domain;
using Assets.Resources.Scripts.Economy.Domain;

namespace Assets.Resources.Scripts.World.Domain
{
    /// <summary>
    /// Encounter-aware battle simulation: builds enemy fighters from EnemyCatalog and a
    /// recommended-power player party, then batches fights for balance validation.
    /// </summary>
    public static class EncounterBattleSim
    {
        public const float TargetNormalWinRate = 0.85f;
        public const float TargetEliteWinRate = 0.60f;
        public const float TargetBossWinRate = 0.40f;
        public const float WinRateTolerance = 0.22f;

        /// <summary>
        /// Multiplier from enemy-score <see cref="EnemyCatalog.RecommendedPower"/> to the
        /// player-facing recommended power (composition + auto-battle friction).
        /// Tuned so sims land near Normal 85% / Elite 60% / Boss 40%.
        /// </summary>
        public static float PlayerPowerRatio(BattleStageType stage, string encounterId = null)
        {
            var ratio = stage switch
            {
                // Tuned with muted enemy burn/stun/shield + player Magki/Asra proxies.
                BattleStageType.Normal => 1.30f,
                BattleStageType.Elite => 1.28f,
                // First-clear band 35–45% with skill approximations active.
                BattleStageType.Boss => 1.16f,
                _ => 1.30f
            };
            return ratio * RegionFactor(encounterId);
        }

        /// <summary>Later nodes pack denser curve enemies; tip power scales up so win bands stay honest.</summary>
        public static float RegionFactor(string encounterId)
        {
            if (string.IsNullOrEmpty(encounterId)) return 1f;
            if (encounterId.Contains("rift")) return 1.10f;
            if (encounterId.Contains("frontier")) return 1.00f;
            if (encounterId.Contains("abyss")) return 1.15f;
            // Convoy is an early trade fork after Outer (not late-game).
            if (encounterId.Contains("convoy")) return 1.05f;
            // Late-content residual: tip power tuned for Normal 80–90% / Elite 60–70% / Boss 35–45%.
            if (encounterId.Contains("mid_signal")) return 1.035f;
            if (encounterId.Contains("mid_echo")) return 1.14f;
            if (encounterId.Contains("mid_patrol")) return 1.12f;
            if (encounterId.Contains("mid_overcharge")) return 1.08f;
            if (encounterId.Contains("mid_")) return 1.05f;
            return 1f;
        }

        /// <summary>Player-facing recommended power used by stage tips and the simulator.</summary>
        public static int RecommendedPlayerPower(string encounterId)
        {
            var enemy = EnemyCatalog.RecommendedPower(encounterId);
            var stage = EnemyTierRules.InferStageType(EncounterCatalog.Get(encounterId));
            return Math.Max(50, (int)Math.Round(enemy * PlayerPowerRatio(stage, encounterId)));
        }

        public sealed class EquipmentBudget
        {
            public int ItemCount;
            public EquipRarity MinimumRarity;
            public int Ascension;
        }

        /// <summary>Expected equipment budget by chapter; recommendation numbers remain unchanged.</summary>
        public static EquipmentBudget ExpectedEquipmentBudget(string encounterId)
        {
            if (string.IsNullOrEmpty(encounterId) || encounterId.Contains("outer"))
                return new EquipmentBudget { ItemCount = 0, MinimumRarity = EquipRarity.TierE, Ascension = 0 };
            if (encounterId.Contains("mining"))
                return new EquipmentBudget { ItemCount = 1, MinimumRarity = EquipRarity.TierB, Ascension = 1 };
            if (encounterId.Contains("rift") || encounterId.Contains("convoy"))
                return new EquipmentBudget { ItemCount = 2, MinimumRarity = EquipRarity.TierB, Ascension = 1 };
            return new EquipmentBudget { ItemCount = 3, MinimumRarity = EquipRarity.TierA, Ascension = 2 };
        }

        public sealed class EncounterBatch
        {
            public string EncounterId;
            public string RegionId;
            public BattleStageType StageType;
            public int RecommendedPower;
            public int PlayerPower;
            public BattleSimulator.BatchReport Report;
        }

        public sealed class ChapterReport
        {
            public readonly List<EncounterBatch> Rows = new List<EncounterBatch>();
            public string Csv;
            public string Markdown;
            public bool TargetsOk;
        }

        public static List<BattleSimulator.Fighter> BuildEnemies(string encounterId)
        {
            var encounter = EncounterCatalog.Get(encounterId);
            var list = new List<BattleSimulator.Fighter>();
            if (encounter?.enemies == null) return list;
            for (var i = 0; i < encounter.enemies.Length; i++)
            {
                var slot = encounter.enemies[i];
                if (EnemyCatalog.IsEmptySlot(slot)) continue;
                var resolved = EnemyCatalog.Resolve(encounter, slot, i);
                if (resolved == null) continue;
                var hp = resolved.Health;
                // RecommendedPower sums boss phases; sim must fight the same HP budget.
                if (!string.IsNullOrEmpty(slot.profileId))
                {
                    var profile = EnemyCatalog.Get(slot.profileId);
                    if (profile?.phases != null && profile.phases.Length > 1)
                    {
                        hp = 0f;
                        foreach (var phase in profile.phases)
                            if (phase != null) hp += phase.health;
                    }
                }

                list.Add(BattleSimulator.FromStats(
                    resolved.ProfileId,
                    false,
                    i,
                    hp,
                    resolved.Attack,
                    resolved.Defense,
                    resolved.Speed,
                    resolved.Accuracy,
                    resolved.Dodge,
                    resolved.Critical,
                    resolved.CriticalDamage,
                    0f,
                    resolved.Role));
            }

            return list;
        }

        public static EncounterBatch SimulateEncounter(
            string encounterId,
            int fights = 80,
            long seed = 42,
            float? playerPowerRatio = null)
        {
            var encounter = EncounterCatalog.Get(encounterId);
            var stage = EnemyTierRules.InferStageType(encounter);
            var enemyScore = EnemyCatalog.RecommendedPower(encounterId);
            var rec = playerPowerRatio.HasValue
                ? Math.Max(50, (int)Math.Round(enemyScore * playerPowerRatio.Value))
                : RecommendedPlayerPower(encounterId);
            var enemies = BuildEnemies(encounterId);
            // Match enemy headcount so action economy does not swamp the power budget.
            var slots = enemies.Count < 1 ? 1 : Math.Min(5, enemies.Count);
            var players = BattleSimulator.PartyFromPowerBudget(rec, slots);
            var report = BattleSimulator.RunBatch(players, enemies, fights, seed);
            return new EncounterBatch
            {
                EncounterId = encounterId,
                RegionId = GuessRegion(encounterId),
                StageType = stage,
                RecommendedPower = rec,
                PlayerPower = rec,
                Report = report
            };
        }

        /// <summary>Same encounter and power budget, with an explicit ★0/★1/★2 equipment loadout.</summary>
        public static BattleSimulator.BatchReport SimulateEncounterWithEquipment(
            string encounterId, int ascension, int fights = 80, long seed = 42)
        {
            var rec = RecommendedPlayerPower(encounterId);
            var enemies = BuildEnemies(encounterId);
            var slots = enemies.Count < 1 ? 1 : Math.Min(5, enemies.Count);
            var players = BattleSimulator.PartyFromPowerBudget(rec, slots);
            var equipment = new EquipInstanceV2
            {
                itemDefId = "eq_rail_rifle",
                rarity = EquipRarity.TierB,
                quality = 3,
                level = 1,
                ascension = Math.Max(0, ascension),
                durability = 100
            };
            var stats = EquipmentV2Rules.Stats(equipment, "Assassin");
            if (ascension > 0)
            {
                foreach (var player in players)
                {
                    player.Attack += stats.attack;
                    player.MaxHp += stats.hp;
                    player.Hp = player.MaxHp;
                    player.Defense += stats.defense;
                    player.Accuracy += stats.accuracy;
                    player.Critical += stats.critical;
                    player.Speed += stats.speed;
                }
            }
            return BattleSimulator.RunBatch(players, enemies, fights, seed);
        }

        public static ChapterReport SimulateChapterCurve(int fightsPerEncounter = 60, long seed = 42)
        {
            var ids = new[]
            {
                // Ch1 outer
                "enc_outer_main", "enc_outer_s5", "enc_outer_boss",
                // Ch2 mining
                "enc_mining_main", "enc_mining_s5", "enc_mining_boss",
                // Ch3 rift → frontier
                "enc_rift_main", "enc_rift_s7", "enc_frontier_boss",
                // Ch5–6 late-content residual
                "enc_mid_patrol", "enc_mid_static", "enc_mid_overcharge", "enc_mid_echo", "enc_mid_signal"
            };

            var chapter = new ChapterReport();
            foreach (var id in ids)
                chapter.Rows.Add(SimulateEncounter(id, fightsPerEncounter, seed));

            chapter.TargetsOk = true;
            foreach (var row in chapter.Rows)
            {
                var target = TargetFor(row.StageType);
                if (Math.Abs(row.Report.WinRate - target) > WinRateTolerance)
                    chapter.TargetsOk = false;
            }

            chapter.Csv = ToCsv(chapter);
            chapter.Markdown = ToMarkdown(chapter);
            return chapter;
        }

        public static float TargetFor(BattleStageType stage) =>
            stage switch
            {
                BattleStageType.Elite => TargetEliteWinRate,
                BattleStageType.Boss => TargetBossWinRate,
                _ => TargetNormalWinRate
            };

        private static string GuessRegion(string encounterId)
        {
            if (string.IsNullOrEmpty(encounterId)) return "";
            if (encounterId.Contains("outer")) return WorldConstants.OuterBeltId;
            if (encounterId.Contains("mining")) return WorldConstants.MiningSpurId;
            if (encounterId.Contains("rift")) return WorldConstants.QuantumRiftId;
            if (encounterId.Contains("abyss")) return WorldConstants.AbyssalEdgeId;
            if (encounterId.Contains("convoy")) return WorldConstants.ConvoyLaneId;
            if (encounterId.Contains("frontier")) return WorldConstants.FrontierBossId;
            if (encounterId.Contains("mid_")) return WorldConstants.FrontierBossId;
            return "";
        }

        private static string ToCsv(ChapterReport chapter)
        {
            var sb = new StringBuilder();
            sb.AppendLine("encounterId,regionId,stage,recPower,playerPower,fights,winRate,avgRounds,avgPlayerDmg,avgEnemyDmg,p10,p50,p90,target,delta");
            foreach (var row in chapter.Rows)
            {
                var t = TargetFor(row.StageType);
                sb.Append(row.EncounterId).Append(',')
                    .Append(row.RegionId).Append(',')
                    .Append(row.StageType).Append(',')
                    .Append(row.RecommendedPower).Append(',')
                    .Append(row.PlayerPower).Append(',')
                    .Append(row.Report.Fights).Append(',')
                    .Append(row.Report.WinRate.ToString("0.####", CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.Report.AvgRounds.ToString("0.##", CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.Report.AvgPlayerDamage.ToString("0.#", CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.Report.AvgEnemyDamage.ToString("0.#", CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.Report.P10PlayerDamage.ToString("0.#", CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.Report.P50PlayerDamage.ToString("0.#", CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.Report.P90PlayerDamage.ToString("0.#", CultureInfo.InvariantCulture)).Append(',')
                    .Append(t.ToString("0.##", CultureInfo.InvariantCulture)).Append(',')
                    .Append((row.Report.WinRate - t).ToString("0.####", CultureInfo.InvariantCulture))
                    .AppendLine();
            }

            return sb.ToString();
        }

        private static string ToMarkdown(ChapterReport chapter)
        {
            var sb = new StringBuilder();
            sb.AppendLine("| 遭遇 | 档 | 推荐战力 | 玩家战力 | 胜率 | 目标 | Δ | 均回合 | 伤害 P50 |");
            sb.AppendLine("| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
            foreach (var row in chapter.Rows)
            {
                var t = TargetFor(row.StageType);
                sb.Append("| ").Append(row.EncounterId)
                    .Append(" | ").Append(row.StageType)
                    .Append(" | ").Append(row.RecommendedPower)
                    .Append(" | ").Append(row.PlayerPower)
                    .Append(" | ").Append((row.Report.WinRate * 100f).ToString("0.0", CultureInfo.InvariantCulture)).Append('%')
                    .Append(" | ").Append((t * 100f).ToString("0", CultureInfo.InvariantCulture)).Append('%')
                    .Append(" | ").Append(((row.Report.WinRate - t) * 100f).ToString("0.0", CultureInfo.InvariantCulture))
                    .Append(" | ").Append(row.Report.AvgRounds.ToString("0.0", CultureInfo.InvariantCulture))
                    .Append(" | ").Append(row.Report.P50PlayerDamage.ToString("0", CultureInfo.InvariantCulture))
                    .AppendLine(" |");
            }

            sb.AppendLine();
            sb.Append("Targets within ±").Append((WinRateTolerance * 100f).ToString("0", CultureInfo.InvariantCulture))
                .Append("%: ").Append(chapter.TargetsOk ? "OK" : "NEEDS TUNE");
            return sb.ToString();
        }
    }
}
