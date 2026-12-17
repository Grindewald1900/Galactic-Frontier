using System.Collections.Generic;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Workshop facility <b>items</b> (inventory) use <c>fac_*</c> ids.
    /// Ship upgrade modules keep <c>mod_*</c> in <see cref="World.Domain.ShipModuleCatalog"/>.
    /// </summary>
    public static class FacilityItemIds
    {
        public const string Armor = "fac_armor";
        public const string Reactor = "fac_reactor";
        public const string Cargo = "fac_cargo";
        public const string Synth = "fac_synth";

        /// <summary>Legacy inventory ids that collided with ship module ids.</summary>
        public static readonly Dictionary<string, string> LegacyToCurrent = new Dictionary<string, string>
        {
            ["mod_armor"] = Armor,
            ["mod_reactor"] = Reactor,
            ["mod_cargo"] = Cargo,
            ["mod_synth"] = Synth
        };

        public static string Migrate(string itemDefId)
        {
            if (string.IsNullOrEmpty(itemDefId)) return itemDefId;
            return LegacyToCurrent.TryGetValue(itemDefId, out var mapped) ? mapped : itemDefId;
        }
    }
}
