using Assets.Resources.Scripts.Economy.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class ConsumableRulesTests
    {
        [Test]
        public void Ration_AddsSortiePrepCharge()
        {
            Assert.AreEqual(1, ConsumableRules.AfterUseRation(0));
            Assert.AreEqual(ConsumableRules.MaxSortiePrepCharges,
                ConsumableRules.AfterUseRation(ConsumableRules.MaxSortiePrepCharges));
        }

        [Test]
        public void BattleStart_ConsumesChargeForAtkBonus()
        {
            Assert.IsTrue(ConsumableRules.TryConsumeCharge(2, out var rem, out var bonus));
            Assert.AreEqual(1, rem);
            Assert.AreEqual(ConsumableRules.SortiePrepAtkBonus, bonus);
            Assert.IsFalse(ConsumableRules.TryConsumeCharge(0, out rem, out bonus));
            Assert.AreEqual(0f, bonus);
        }

        [Test]
        public void FieldRation_IsCatalogConsumable()
        {
            var def = ItemCatalog.Get(ConsumableRules.FieldRationDefId);
            Assert.NotNull(def);
            Assert.AreEqual(ItemCategory.Consumable, def.category);
            Assert.IsTrue(def.descriptionEn.Contains("ATK") || def.descriptionEn.Contains("sortie"));
        }
    }
}
