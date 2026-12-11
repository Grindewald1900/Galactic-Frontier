using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Assets.Resources.Scripts.Battle.Domain;
using Assets.Resources.Scripts.Deck.Domain;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Progression.Domain;
using Assets.Resources.Scripts.World.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class Phase1GrowthRunBTests
    {
        private static HashSet<string> Owned(params string[] ids) => new HashSet<string>(ids);

        [Test]
        public void Train_Gives30Percent()
        {
            Assert.AreEqual(30f, OfflineXpRules.TrainingXp(100f), 0.0001f);
        }

        [Test]
        public void Train_CardCannotBeInTwoDecks()
        {
            var state = DeckStateFactory.CreateNewPlayerState();
            state.decks[0].slotCardIds[0] = "frontline";
            state.decks[0].trainingCardIds.Add("reserve");
            state.decks[1].slotCardIds[0] = "reserve";
            Assert.IsTrue(DeckRules.TryStart(
                state, state.decks[1].deckId, DeckActionType.AutoCombat, "region", 1,
                Owned("frontline", "reserve")).Success);
            var result = DeckRules.TryStart(
                state, state.decks[0].deckId, DeckActionType.Train, "region", 2,
                Owned("frontline", "reserve"));
            Assert.IsFalse(result.Success);
            Assert.AreEqual(DeckCommandError.CardOccupied, result.Error);
        }

        [Test]
        public void Train_OfflineSettles()
        {
            Assert.AreEqual(12d, OfflineXpRules.EffectiveHours(16d), 0.0001d);
            Assert.AreEqual(3.6f, OfflineXpRules.TrainingXp(12f), 0.0001d);
        }

        [Test]
        public void OfflineXp_FullUntil8h()
        {
            Assert.AreEqual(8d, OfflineXpRules.EffectiveHours(8d), 0.0001d);
        }

        [Test]
        public void OfflineXp_HalfAfter8h()
        {
            Assert.AreEqual(12d, OfflineXpRules.EffectiveHours(16d), 0.0001d);
        }

        [Test]
        public void OfflineResources_Unaffected()
        {
            Assert.AreEqual(1600, OfflineRules.ScaleReward(16 * 100, OfflineRules.YieldRatio(16 * 3600, 24 * 3600)));
        }

        [Test]
        public void FarmWear_ResetsAfterService()
        {
            Assert.AreEqual(0, FarmWearRules.ResetAfterService(10));
            Assert.AreEqual(0, FarmWearRules.ResetAfterService(4));
        }

        [Test]
        public void Calibration_StarterPanel_UsesRankMultiplier()
        {
            var f = Calibration.StarterPanelPower(10, EnergyRank.F);
            var e = Calibration.StarterPanelPower(10, EnergyRank.E);
            Assert.Greater(e, f);
        }

        [Test]
        public void Calibration_PrintsTargetDays()
        {
            var rows = Calibration.BuildStarterCurve();
            Assert.AreEqual(8, rows.Count);
            Console.WriteLine("[Phase1 1.8] unit=18 XP per 45s cycle at multiplier 1.0 (1440/hour)");
            Console.WriteLine(Calibration.ToMarkdown(rows));
        }
    }

    internal static class Calibration
    {
        private const float FarmXpPerHourAtMultiplierOne = 18f * 3600f / WorldConstants.FarmCycleSeconds;

        internal sealed class Row
        {
            internal int Day;
            internal int Level;
            internal EnergyRank Rank;
            internal int PanelPower;
            internal string RegionId;
            internal string EncounterId;
            internal int RecommendedPower;
            internal float WinRate;
        }

        internal static List<Row> BuildStarterCurve()
        {
            var days = new[] { 1, 2, 3, 7, 14, 30, 60, 90 };
            var rows = new List<Row>(days.Length);
            var previousDay = 0;
            var state = new CombatXpState { Level = 1 };
            var rank = EnergyRank.F;
            foreach (var day in days)
            {
                var hours = day == 1 ? 6f : (day - previousDay) * 10f;
                var regionId = RegionForDay(day);
                var gained = hours * FarmXpPerHourAtMultiplierOne * ProgressionRules.RegionXpMultiplier(regionId);
                state = ProgressionRules.ApplyCombatXp(state, rank, gained);
                while (state.AtCap && rank < EnergyRank.S)
                {
                    rank = ProgressionRules.NextRank(rank);
                    state = ProgressionRules.DumpStoredCombatXp(state, rank);
                }

                var encounterId = RegionCatalog.Get(regionId)?.farmEncounterId ?? "";
                var panelPower = StarterPanelPower(state.Level, rank);
                var enemies = EncounterBattleSim.BuildEnemies(encounterId);
                var report = BattleSimulator.RunBatch(
                    BattleSimulator.PartyFromPowerBudget(panelPower, 3), enemies, 120, 42L + day);
                rows.Add(new Row
                {
                    Day = day,
                    Level = state.Level,
                    Rank = rank,
                    PanelPower = panelPower,
                    RegionId = regionId,
                    EncounterId = encounterId,
                    RecommendedPower = EncounterBattleSim.RecommendedPlayerPower(encounterId),
                    WinRate = report.WinRate
                });
                previousDay = day;
            }
            return rows;
        }

        // These are the actual CardEntity panel getter inputs for the default Asra/Magki/Sernia
        // starter kits, including the current character-kit expertises and RankAttrMultiplier.
        internal static int StarterPanelPower(int level, EnergyRank rank)
        {
            var attr = CardBalanceRules.BaseAtLevel(level);
            var mult = ProgressionRules.RankAttrMultiplier(rank);
            var asra = Power(attr.Health * 1.05f * mult, attr.Attack, attr.Defense, attr.Speed,
                attr.Accuracy * 1.12f, attr.Dodge, attr.Critical, attr.CriticalDamage,
                attr.DamageReduction, attr.EnergyRate * 1.40f);
            var magki = Power(attr.Health * 1.205f * mult, attr.Attack, attr.Defense * 1.12f * mult, attr.Speed,
                attr.Accuracy, attr.Dodge, attr.Critical, attr.CriticalDamage,
                attr.DamageReduction, attr.EnergyRate);
            var sernia = Power(attr.Health * mult, attr.Attack * 1.205f * mult, attr.Defense * mult, attr.Speed,
                attr.Accuracy, attr.Dodge, attr.Critical * 1.12f, attr.CriticalDamage * 1.05f,
                attr.DamageReduction, attr.EnergyRate);
            return asra + magki + sernia;
        }

        internal static string ToMarkdown(List<Row> rows)
        {
            var sb = new StringBuilder();
            sb.AppendLine("| 天数 | 主力等级(rank) | 面板战力 | 区域 | 匹配遭遇 | 推荐战力 | 胜率 |");
            sb.AppendLine("| ---: | --- | ---: | --- | --- | ---: | ---: |");
            foreach (var row in rows)
                sb.Append("| ").Append(row.Day).Append(" | Lv").Append(row.Level).Append(' ').Append(row.Rank)
                    .Append(" | ").Append(row.PanelPower).Append(" | ").Append(row.RegionId)
                    .Append(" | ").Append(row.EncounterId).Append(" | ").Append(row.RecommendedPower)
                    .Append(" | ").Append((row.WinRate * 100f).ToString("0.0", CultureInfo.InvariantCulture)).Append("% |\n");
            return sb.ToString();
        }

        private static int Power(float health, float attack, float defense, float speed,
            float accuracy, float dodge, float critical, float criticalDamage,
            float damageReduction, float energy) =>
            CombatPowerRules.Score(health, attack, defense, speed, accuracy, dodge,
                critical, criticalDamage, damageReduction, energy);

        private static string RegionForDay(int day) => day switch
        {
            <= 1 => WorldConstants.OuterBeltId,
            2 => WorldConstants.MiningSpurId,
            3 => WorldConstants.ConvoyLaneId,
            <= 7 => WorldConstants.QuantumRiftId,
            <= 14 => WorldConstants.AbyssalEdgeId,
            _ => WorldConstants.FrontierBossId
        };
    }
}
