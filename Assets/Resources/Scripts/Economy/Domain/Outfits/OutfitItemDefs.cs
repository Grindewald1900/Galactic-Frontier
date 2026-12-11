using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Economy.Domain.Outfits
{
    /// <summary>Runtime item rows seeded from the authored outfit id list before Resources is available.</summary>
    public static class OutfitItemDefs
    {
        public const string TailorVoucherDefId = "con_outfit_voucher";

        private static readonly string[] CharacterIds =
        {
            "asra", "magki", "sernia", "ibalon", "luna", "cole", "vex", "nyx", "rynn", "kael",
            "groth", "lyra", "orin", "dax", "mira", "solen", "brann", "tess", "juno", "pike",
            "wren", "hale", "lumen", "ash", "zara", "keth", "voss", "nira", "quill", "draven",
            "sable", "yara", "thorn", "cinder", "rook", "faye", "korin", "vega", "pax", "ion",
            "seraph", "flint"
        };

        public static IReadOnlyList<ItemDef> All
        {
            get
            {
                var result = new List<ItemDef>(CharacterIds.Length + 1);
                foreach (var id in CharacterIds)
                {
                    var itemId = "outfit_" + id + "_s1";
                    result.Add(new ItemDef
                    {
                        itemDefId = itemId,
                        displayNameEn = itemId,
                        displayNameZh = itemId,
                        descriptionEn = "Character outfit item.",
                        descriptionZh = "角色时装道具。",
                        category = (ItemCategory)6,
                        resourceTier = ResourceTier.Gear,
                        icon = "outfit_" + id,
                        stackable = false,
                        maxStack = 1,
                        baseCost = 1
                    });
                }

                result.Add(new ItemDef
                {
                    itemDefId = TailorVoucherDefId,
                    displayNameEn = "Tailor Voucher",
                    displayNameZh = "裁缝券",
                    descriptionEn = "Voucher used by the Starport tailor.",
                    descriptionZh = "星港裁缝使用的兑换券。",
                    category = ItemCategory.Consumable,
                    resourceTier = ResourceTier.Gear,
                    icon = TailorVoucherDefId,
                    stackable = true,
                    maxStack = 999,
                    baseCost = 10
                });
                return result;
            }
        }

        public static string IconKeyFor(string characterName)
        {
            if (string.IsNullOrEmpty(characterName)) return "item_generic";
            return "outfit_" + characterName.ToLowerInvariant();
        }
    }
}
