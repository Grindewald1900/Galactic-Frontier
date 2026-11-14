using System.Collections.Generic;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Chapter 1–3 hourly production/consumption budget and starport buy prices used by the simulator.
    /// Shop prices mirror <c>NpcShopCatalog</c> (MarketDomain cannot be referenced here).
    /// </summary>
    public static class EconomyBudgetRules
    {
        private static readonly Dictionary<string, int> ShopBuy = new Dictionary<string, int>
        {
            ["mat_scrap"] = 4,
            ["mat_iron_ore"] = 6,
            ["mat_crystal_sand"] = 8,
            ["mat_fungal"] = 7,
            ["mat_alloy_plate"] = 18,
            ["mat_energy_cell"] = 22,
            ["mat_biofiber"] = 14,
            ["mat_repair_parts"] = 8,
            ["con_repair_kit"] = 35,
            ["con_field_ration"] = 5,
            ["con_recruit_ticket"] = 40
        };

        public static IEnumerable<string> ShopItemIds() => ShopBuy.Keys;

        public static int ShopBuyPrice(string itemDefId) =>
            !string.IsNullOrEmpty(itemDefId) && ShopBuy.TryGetValue(itemDefId, out var p) ? p : 0;

        /// <summary>Expected gather units / hour for one node at <see cref="EconomyConstants.GatherCycleSeconds"/>.</summary>
        public static float GatherUnitsPerHour(int outputQtyPerCycle) =>
            outputQtyPerCycle * (3600f / EconomyConstants.GatherCycleSeconds);

        public sealed class ChapterBudget
        {
            public int Chapter;
            public string TitleZh;
            public float IronOrePerHour;
            public float ScrapPerHour;
            public float CrystalPerHour;
            public float FungalPerHour;
            public float EnergyPerHour;
            public float PartsCraftCapacityPerHour;
            public float KitCraftCapacityPerHour;
            public float AlloyCraftCapacityPerHour;
            public float KitCombatSinkPerHour;
            public string NotesZh;
        }

        /// <summary>
        /// Nominal active-play budgets (one gather job + workshop crafting when mats allow).
        /// </summary>
        public static IReadOnlyList<ChapterBudget> ChapterBudgets() => new[]
        {
            new ChapterBudget
            {
                Chapter = 1,
                TitleZh = "起航（外缘）",
                IronOrePerHour = GatherUnitsPerHour(2), // node_outer_iron
                ScrapPerHour = 24f, // combat + quest seed average
                CrystalPerHour = 0f,
                FungalPerHour = 0f,
                EnergyPerHour = 0f,
                PartsCraftCapacityPerHour = 3600f / 20f, // rcp_salvage_parts
                KitCraftCapacityPerHour = 3600f / 45f,
                AlloyCraftCapacityPerHour = 3600f / 30f,
                KitCombatSinkPerHour = 2f,
                NotesZh = "单采集铁矿；零件/合金可从废料线自制；维修包商店价高于自制。"
            },
            new ChapterBudget
            {
                Chapter = 2,
                TitleZh = "工坊（矿脉）",
                IronOrePerHour = GatherUnitsPerHour(2),
                ScrapPerHour = 30f,
                CrystalPerHour = GatherUnitsPerHour(2),
                FungalPerHour = GatherUnitsPerHour(2),
                EnergyPerHour = 0f,
                PartsCraftCapacityPerHour = 3600f / 20f,
                KitCraftCapacityPerHour = 3600f / 45f,
                AlloyCraftCapacityPerHour = 3600f / 30f,
                KitCombatSinkPerHour = 3f,
                NotesZh = "双采晶砂/菌毯开能源与合成链；合金板进入装甲框架。"
            },
            new ChapterBudget
            {
                Chapter = 3,
                TitleZh = "裂隙（补给）",
                IronOrePerHour = GatherUnitsPerHour(2),
                ScrapPerHour = 36f,
                CrystalPerHour = GatherUnitsPerHour(2),
                FungalPerHour = GatherUnitsPerHour(2),
                EnergyPerHour = GatherUnitsPerHour(1), // node_rift_energy
                PartsCraftCapacityPerHour = 3600f / 20f,
                KitCraftCapacityPerHour = 3600f / 45f,
                AlloyCraftCapacityPerHour = 3600f / 30f,
                KitCombatSinkPerHour = 4f,
                NotesZh = "裂隙能量芯入口；补给任务要求星港交易；等离子刃消耗线圈+合金。"
            }
        };
    }
}
