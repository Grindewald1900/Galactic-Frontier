using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.World.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class EquipmentV2WiringTests
    {
        [Test]
        public void Sim_EquipmentRaisesWinRate()
        {
            const string encounterId = "enc_mining_s5";
            const int trials = 400;
            var noGear = EncounterBattleSim.SimulateEncounterWithEquipment(encounterId, 0, trials, 90210);
            var star2 = EncounterBattleSim.SimulateEncounterWithEquipment(encounterId, 2, trials, 90210);
            System.Console.WriteLine(
                $"Sim_EquipmentRaisesWinRate encounter={encounterId} trials={trials} star0={noGear.WinRate:0.000} star2={star2.WinRate:0.000}");
            Assert.Greater(star2.WinRate, noGear.WinRate,
                $"star0={noGear.WinRate:0.000}, star2={star2.WinRate:0.000}, encounter={encounterId}, trials={trials}");
        }

        [Test]
        public void Sim_EquipmentBudget_UsesChapterExpectations()
        {
            var chapter1 = EncounterBattleSim.ExpectedEquipmentBudget("enc_outer_main");
            var chapter2 = EncounterBattleSim.ExpectedEquipmentBudget("enc_mining_main");
            var chapter3 = EncounterBattleSim.ExpectedEquipmentBudget("enc_rift_main");
            Assert.AreEqual(0, chapter1.ItemCount);
            Assert.AreEqual(1, chapter2.Ascension);
            Assert.AreEqual(2, chapter3.ItemCount);
        }

        [Test]
        public void CombatBonuses_V2PublishesSecondaryStats()
        {
            var e = new EquipInstanceV2
            {
                instanceId = "test",
                itemDefId = "eq_rail_rifle",
                rarity = EquipRarity.TierB,
                quality = 3,
                level = 2,
                ascension = 2,
                durability = 100,
                equippedToCardId = "card"
            };
            EquipmentV2RuntimeState.Instances = new[] { e };
            var bonuses = EquipmentCombatRules.ForCard("card", null);
            Assert.Greater(bonuses.attack, 0f);
            Assert.GreaterOrEqual(bonuses.accuracy, 0f);
            Assert.GreaterOrEqual(bonuses.critical, 0f);
            EquipmentV2RuntimeState.Instances = null;
        }

        [Test]
        public void V2EconomySourcesAndSinks_AreValidatedFromRules()
        {
            var report = EconomyIntegrityValidator.Validate();
            Assert.IsTrue(report.Ok, report.ToMarkdown());
        }

    }
}
