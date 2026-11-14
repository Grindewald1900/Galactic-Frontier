using Assets.Resources.Scripts.Battle.Domain;
using Assets.Resources.Scripts.World.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class BattleSimulatorTests
    {
        [Test]
        public void EqualPower_IsDeterministicForSameSeed()
        {
            var players = BattleSimulator.PartyFromPowerBudget(400);
            var enemies = BattleSimulator.PartyFromPowerBudget(400);
            foreach (var e in enemies) e.IsPlayer = false;
            var a = BattleSimulator.RunOne(players, enemies, 99);
            var b = BattleSimulator.RunOne(players, enemies, 99);
            Assert.AreEqual(a.Outcome, b.Outcome);
            Assert.AreEqual(a.Rounds, b.Rounds);
            Assert.AreEqual(a.PlayerDamageDealt, b.PlayerDamageDealt, 1e-3f);
        }

        [Test]
        public void Batch_ReportsWinRateAndDamageSpread()
        {
            var players = BattleSimulator.PartyFromPowerBudget(500);
            var enemies = BattleSimulator.PartyFromPowerBudget(350);
            foreach (var e in enemies) e.IsPlayer = false;
            var report = BattleSimulator.RunBatch(players, enemies, 40, 7);
            Assert.AreEqual(40, report.Fights);
            Assert.AreEqual(report.Wins + report.Losses, report.Fights);
            Assert.Greater(report.WinRate, 0.5f);
            Assert.Greater(report.AvgRounds, 0f);
            Assert.LessOrEqual(report.P10PlayerDamage, report.P50PlayerDamage);
            Assert.LessOrEqual(report.P50PlayerDamage, report.P90PlayerDamage);
            Assert.IsTrue(report.Markdown.Contains("Win rate"));
        }

        [Test]
        public void EncounterSim_OuterNormal_FavoursPlayerAtRecommendedBand()
        {
            var batch = EncounterBattleSim.SimulateEncounter("enc_outer_main", 50, 11);
            Assert.AreEqual(BattleStageType.Normal, batch.StageType);
            Assert.Greater(batch.RecommendedPower, 100);
            Assert.Greater(batch.Report.WinRate, 0.55f);
        }

        [Test]
        public void ChapterCurve_StaysWithinToleranceBands()
        {
            var chapter = EncounterBattleSim.SimulateChapterCurve(80, 42);
            Assert.AreEqual(9, chapter.Rows.Count);
            Assert.IsNotEmpty(chapter.Markdown);
            Assert.IsTrue(chapter.TargetsOk, chapter.Markdown);
        }
    }
}
