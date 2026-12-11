using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Economy.Domain.Outfits
{
    /// <summary>Immutable lookup over the outfit catalog (Resources/Data/Outfits.json).</summary>
    public sealed class OutfitCatalog
    {
        private readonly Dictionary<string, OutfitDef> byId = new Dictionary<string, OutfitDef>(StringComparer.Ordinal);
        public IReadOnlyList<OutfitDef> All { get; }

        public OutfitCatalog(IEnumerable<OutfitDef> defs)
        {
            var list = new List<OutfitDef>();
            if (defs != null)
            {
                foreach (var d in defs)
                {
                    if (d == null || string.IsNullOrEmpty(d.outfitId) || byId.ContainsKey(d.outfitId))
                        continue;
                    byId[d.outfitId] = d;
                    list.Add(d);
                }
            }
            All = list;
        }

        public bool TryGet(string outfitId, out OutfitDef def)
        {
            def = null;
            return !string.IsNullOrEmpty(outfitId) && byId.TryGetValue(outfitId, out def);
        }

        public static bool IsOutfitItemId(string itemDefId) => itemDefId != null && itemDefId.StartsWith("outfit_", StringComparison.Ordinal);

        public List<OutfitDef> ForCharacter(string characterName)
        {
            var result = new List<OutfitDef>();
            foreach (var d in All)
                if (string.Equals(d.characterName, characterName, StringComparison.Ordinal))
                    result.Add(d);
            return result;
        }
    }
}
