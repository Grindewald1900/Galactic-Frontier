namespace Assets.Resources.Scripts.Economy.Domain
{
    public enum ItemCategory
    {
        Material = 0,
        Intermediate = 1,
        Consumable = 2,
        Equipment = 3,
        ShipModule = 4,
        Blueprint = 5,
        Outfit = 6
    }

    /// <summary>
    /// Production ladder for economy budgeting:
    /// Raw ore → refined mats → components → gear/supplies.
    /// </summary>
    public enum ResourceTier
    {
        None = 0,
        Raw = 1,
        Refined = 2,
        Component = 3,
        Gear = 4
    }

    public enum QualityTier
    {
        Q1 = 1,
        Q2 = 2,
        Q3 = 3,
        Q4 = 4,
        Q5 = 5
    }

    /// <summary>Display letters for Q1–Q5 (F → S). Used by the crafting list and filters.</summary>
    public static class QualityGrade
    {
        public static string Letter(int quality) => quality switch
        {
            1 => "F",
            2 => "D",
            3 => "C",
            4 => "B",
            5 => "S",
            _ => "—"
        };

        public static int FromLetter(string letter)
        {
            if (string.IsNullOrEmpty(letter)) return 0;
            return letter.Trim().ToUpperInvariant() switch
            {
                "F" => 1,
                "D" => 2,
                "C" => 3,
                "B" => 4,
                "S" => 5,
                _ => 0
            };
        }
    }

    public enum RecipeKind
    {
        Process = 0,
        Manufacture = 1
    }

    public enum EquipSlot
    {
        None = 0,
        Weapon = 1,
        Armor = 2,
        Accessory = 3,
        Tool = 4
    }

    public static class EconomyConstants
    {
        public const int WarehouseCapacity = 60;
        public const int DefaultQuality = 2;
        /// <summary>
        /// Chapters 1–3 gather cycle. Locked at 30s so early ore income matches the budget table;
        /// later chapters may raise this via content, not by silently changing the constant.
        /// </summary>
        public const int GatherCycleSeconds = 30;
        /// <summary>Units a gather job may bank before it stalls waiting to be collected.</summary>
        public const int GatherBankCap = 200;
        public const int CraftCycleSeconds = 30;
        /// <summary>Simulated chapter-1 active gather nodes (outer iron).</summary>
        public const int BudgetCh1GatherNodes = 1;
        /// <summary>Simulated chapter-2 dual gather (crystal + fungal) + iron remains available.</summary>
        public const int BudgetCh2GatherNodes = 2;
        /// <summary>Simulated chapter-3 adds rift energy gather.</summary>
        public const int BudgetCh3GatherNodes = 3;
        public const int OnlineFarmCycleSeconds = 45;
        public const int OfflineCapBaseSeconds = 7200;
        public const int OfflineCapSoftSeconds = 43200;
        public const int OfflineCapHardSeconds = 86400;
        public const float OfflineYieldBase = 1.00f;
        public const float OfflineYieldSoft = 1.00f;
        public const float OfflineYieldHard = 1.00f;
        public const int AutoRepairThresholdPercent = 30;
        public const int BaseCombatWear = 2;
        public const string ScrapDefId = "mat_scrap";
        public const string RepairKitDefId = "con_repair_kit";
        /// <summary>Midgame rare mat: abyss/anchor elite + quest seed; sinks into line/ship high tiers.</summary>
        public const string NavShardDefId = "mat_nav_shard";
    }
}
