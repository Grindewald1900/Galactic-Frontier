using System.Collections.Generic;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Supplementary item defs needed by equipment v2 that ItemCatalog does not have yet
    /// (ascension materials + blueprint fragments bpf_*). Kept separate so ItemCatalog is untouched;
    /// merge into ItemCatalog when phase 1 is done with economy files.
    /// </summary>
    public static class EquipmentV2ItemDefs
    {
        public sealed class Def
        {
            public string id, nameEn, nameZh;
            public ItemCategory category;
            public ResourceTier tier;
            public string icon;
        }

        private static readonly Dictionary<string, Def> Defs = new Dictionary<string, Def>();

        static EquipmentV2ItemDefs()
        {
            Add("int_cobalt_cell", "Cobalt Cell", "钴电池芯", ItemCategory.Intermediate, ResourceTier.Component);
            Add("mat_titanium_alloy", "Titanium Alloy", "钛合金", ItemCategory.Material, ResourceTier.Refined);
            Add("int_weave_fiber", "Weave Fiber", "编织纤维", ItemCategory.Intermediate, ResourceTier.Component);
            Add("int_edge_crystal", "Edge Crystal", "刃晶", ItemCategory.Intermediate, ResourceTier.Component);
            foreach (var d in EquipmentV2Catalog.All)
            {
                var bp = EquipmentV2Catalog.GetBlueprint(d.blueprintId);
                if (bp == null) continue;
                Add(bp.fragmentItemId, "Blueprint Fragment: " + d.itemDefId, "图纸碎片：" + d.itemDefId,
                    ItemCategory.Material, ResourceTier.None, "bpf_placeholder");
            }
        }

        private static void Add(string id, string en, string zh, ItemCategory c, ResourceTier t, string icon = null) =>
            Defs[id] = new Def { id = id, nameEn = en, nameZh = zh, category = c, tier = t, icon = icon ?? id };

        public static Def Get(string id) => id != null && Defs.TryGetValue(id, out var d) ? d : null;
        public static IEnumerable<Def> All => Defs.Values;

        /// <summary>True if the id is defined either in ItemCatalog or in this supplement.</summary>
        public static bool Exists(string id) => Get(id) != null || ItemCatalog.Get(id) != null;
    }
}
