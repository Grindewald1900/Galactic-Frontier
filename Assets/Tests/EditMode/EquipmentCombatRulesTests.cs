using System.Collections.Generic;
using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class EquipmentCombatRulesTests
    {
        [Test]
        public void WeaponAndArmor_AddAttackAndDefense()
        {
            var items = new List<InventoryStack>
            {
                Gear("eq_pulse_rifle", "card-a", 80, 2),
                Gear("eq_composite_armor", "card-a", 100, 2)
            };

            var bonuses = EquipmentCombatRules.ForCard("card-a", items);
            Assert.Greater(bonuses.attack, 0f);
            Assert.Greater(bonuses.defense, 0f);
        }

        [Test]
        public void BrokenGear_GrantsNothing()
        {
            var items = new List<InventoryStack>
            {
                Gear("eq_pulse_rifle", "card-a", 0, 2)
            };

            var bonuses = EquipmentCombatRules.ForCard("card-a", items);
            Assert.AreEqual(0f, bonuses.attack);
        }

        [Test]
        public void GatherDrill_ShortensCycle()
        {
            var items = new List<InventoryStack>
            {
                Gear("eq_gather_drill", "card-a", 50, 3)
            };

            var bonuses = EquipmentCombatRules.ForCard("card-a", items);
            Assert.Less(bonuses.gatherCycleMul, 1f);
        }

        private static InventoryStack Gear(string defId, string cardId, int durability, int quality) =>
            new InventoryStack
            {
                itemDefId = defId,
                equippedToCardId = cardId,
                durability = durability,
                maxDurability = durability > 0 ? durability : 1,
                quality = quality,
                quantity = 1
            };
    }
}
