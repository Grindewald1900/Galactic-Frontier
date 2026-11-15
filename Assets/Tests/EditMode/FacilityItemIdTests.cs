using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.World.Domain;
using NUnit.Framework;

namespace GalacticFrontier.Tests.EditMode
{
    public class FacilityItemIdTests
    {
        [Test]
        public void LegacyModIds_MapToFacIds()
        {
            Assert.AreEqual(FacilityItemIds.Armor, FacilityItemIds.Migrate("mod_armor"));
            Assert.AreEqual(FacilityItemIds.Reactor, FacilityItemIds.Migrate("mod_reactor"));
            Assert.AreEqual(FacilityItemIds.Cargo, FacilityItemIds.Migrate("mod_cargo"));
            Assert.AreEqual(FacilityItemIds.Synth, FacilityItemIds.Migrate("mod_synth"));
            Assert.AreEqual("mat_scrap", FacilityItemIds.Migrate("mat_scrap"));
        }

        [Test]
        public void ItemCatalog_UsesFacIds_NotShipModuleCollision()
        {
            Assert.NotNull(ItemCatalog.Get(FacilityItemIds.Armor));
            Assert.NotNull(ItemCatalog.Get(FacilityItemIds.Synth));
            Assert.IsNull(ItemCatalog.Get("mod_armor"));
            Assert.IsNull(ItemCatalog.Get("mod_synth"));
        }

        [Test]
        public void ShipModules_KeepModIds_IncludingSynthLoom()
        {
            Assert.NotNull(ShipModuleCatalog.Get("mod_armor"));
            Assert.NotNull(ShipModuleCatalog.Get("mod_reactor"));
            Assert.NotNull(ShipModuleCatalog.Get("mod_cargo"));
            Assert.NotNull(ShipModuleCatalog.Get("mod_synth"));
            Assert.AreEqual("lifeSupport", ShipModuleCatalog.Get("mod_synth").primaryStat);
            Assert.NotNull(ShipModuleCatalog.Get("mod_nav_mesh"));
            Assert.NotNull(ShipModuleCatalog.Get("mod_capacitor"));
            Assert.AreEqual("scan", ShipModuleCatalog.Get("mod_nav_mesh").primaryStat);
            Assert.AreEqual("energy", ShipModuleCatalog.Get("mod_capacitor").primaryStat);
        }

        [Test]
        public void Recipes_FacilityIds_AreShipModules()
        {
            foreach (var recipe in RecipeCatalog.All)
            {
                if (recipe == null || string.IsNullOrEmpty(recipe.facilityModuleId)) continue;
                Assert.NotNull(
                    ShipModuleCatalog.Get(recipe.facilityModuleId),
                    "Recipe " + recipe.recipeId + " facility " + recipe.facilityModuleId);
                Assert.IsFalse(
                    recipe.facilityModuleId.StartsWith("fac_"),
                    "facilityModuleId must stay on ship mod_* space: " + recipe.recipeId);
            }
        }
    }
}
