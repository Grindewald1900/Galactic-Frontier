using Assets.Resources.Scripts.World.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class EnemyTierRulesTests
    {
        [Test]
        public void EliteEncounters_AreNotJustHigherLevels()
        {
            var outer = EncounterCatalog.Get("enc_outer_s5");
            Assert.AreEqual(BattleStageType.Elite, outer.stageType);
            Assert.AreEqual(EnemyTierRules.MechCommandAura, outer.mechanismKey);

            var mining = EncounterCatalog.Get("enc_mining_s5");
            Assert.AreEqual(BattleStageType.Elite, mining.stageType);
            Assert.AreEqual(EnemyTierRules.MechShieldPack, mining.mechanismKey);
            var barge = EnemyCatalog.Resolve(mining, mining.enemies[0], 0);
            Assert.AreEqual("mining_elite_barge", barge.ProfileId);
            Assert.AreEqual(EnemyTierRules.MechShieldPack, barge.MechanismKey);
            Assert.Greater(barge.Defense, 15f);
        }

        [Test]
        public void RegionElites_UseDistinctMechanisms()
        {
            Assert.AreEqual(EnemyTierRules.MechPhaseShift, EncounterCatalog.Get("enc_rift_s7").mechanismKey);
            Assert.AreEqual(EnemyTierRules.MechLeech, EncounterCatalog.Get("enc_abyss_s7").mechanismKey);
            Assert.AreEqual(EnemyTierRules.MechMarkTarget, EncounterCatalog.Get("enc_convoy_s6").mechanismKey);
            Assert.AreEqual(EnemyTierRules.MechEntropyVeil, EncounterCatalog.Get("enc_frontier_s7").mechanismKey);
        }

        [Test]
        public void LateContentEncounters_UseDistinctMechanisms()
        {
            var elite = EncounterCatalog.Get("enc_mid_static");
            Assert.AreEqual(BattleStageType.Elite, elite.stageType);
            Assert.AreEqual(EnemyTierRules.MechStaticField, elite.mechanismKey);
            var pylon = EnemyCatalog.Resolve(elite, elite.enemies[0], 0);
            Assert.AreEqual("mid_static_pylon", pylon.ProfileId);
            Assert.AreEqual(EnemyTierRules.MechStaticField, pylon.MechanismKey);
            Assert.Greater(pylon.Defense, 20f);

            var over = EncounterCatalog.Get("enc_mid_overcharge");
            Assert.AreEqual(BattleStageType.Elite, over.stageType);
            Assert.AreEqual(EnemyTierRules.MechOvercharge, over.mechanismKey);
            var coreUnit = EnemyCatalog.Resolve(over, over.enemies[0], 0);
            Assert.AreEqual("mid_overcharge_core", coreUnit.ProfileId);
            Assert.Greater(coreUnit.Attack, 18f);

            var echo = EncounterCatalog.Get("enc_mid_echo");
            Assert.AreEqual(BattleStageType.Normal, echo.stageType);
            Assert.AreEqual(EnemyTierRules.MechEchoPulse, echo.mechanismKey);

            var patrol = EncounterCatalog.Get("enc_mid_patrol");
            Assert.AreEqual(BattleStageType.Normal, patrol.stageType);

            var boss = EncounterCatalog.Get("enc_mid_signal");
            Assert.IsTrue(boss.isBoss);
            Assert.AreEqual(EnemyTierRules.MechSignalJam, boss.mechanismKey);
            var core = EnemyCatalog.Resolve(boss, boss.enemies[0], 0);
            Assert.AreEqual("mid_signal_core", core.ProfileId);
            Assert.IsTrue(core.HasPhases);
            Assert.AreEqual(BattleStageType.Boss, core.StageType);
        }

        [Test]
        public void Bosses_KeepPhasesOrHeavyCurve()
        {
            var outer = EnemyCatalog.Get("outer_flagship");
            Assert.AreEqual(2, outer.phases.Length);
            var frontier = EncounterCatalog.Get("enc_frontier_boss");
            Assert.IsTrue(frontier.isBoss);
            var core = EnemyCatalog.Resolve(frontier, frontier.enemies[0], 0);
            Assert.AreEqual("frontier_anchor_core", core.ProfileId);
            Assert.IsTrue(core.HasPhases);
            Assert.AreEqual(BattleStageType.Boss, core.StageType);
        }

        [Test]
        public void CurveElite_AppliesMarkTargetNotFlatScale()
        {
            var enc = new EncounterConfig
            {
                encounterId = "enc_convoy_s6_test",
                stageType = BattleStageType.Elite,
                mechanismKey = EnemyTierRules.MechMarkTarget,
                enemies = new[]
                {
                    new EncounterEnemySlot { characterKey = "Asra", level = 5, weight = 1 }
                }
            };
            var resolved = EnemyCatalog.Resolve(enc, enc.enemies[0], 0);
            Assert.AreEqual(EnemyTierRules.MechMarkTarget, resolved.MechanismKey);
            Assert.AreEqual("Hunter", resolved.Role);
            Assert.Greater(resolved.Accuracy, EnemyCatalog.Accuracy);
            Assert.Greater(resolved.Critical, EnemyCatalog.Critical);
        }

        [Test]
        public void NormalFogAmbush_LowersAccuracy()
        {
            var enc = EncounterCatalog.Get("enc_outer_s4");
            var fog = EnemyCatalog.Resolve(enc, enc.enemies[0], 0);
            Assert.AreEqual(EnemyTierRules.MechFogAccuracy, fog.MechanismKey);
        }
    }
}
