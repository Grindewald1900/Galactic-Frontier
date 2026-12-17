namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Midgame (chapters 4–6) cost curves: production-line tier upgrades and high ship-module nav-shard tax.
    /// Keeps inflation in check by raising sinks alongside late gather.
    /// </summary>
    public static class MidgameEconomyRules
    {
        /// <summary>Ship module levels at or above this require nav shards per upgrade.</summary>
        public const int ModuleNavShardMinLevel = 4;

        /// <summary>Nav shards charged when upgrading a module to <paramref name="nextLevel"/>.</summary>
        public static int NavShardCostForModule(int nextLevel)
        {
            if (nextLevel < ModuleNavShardMinLevel) return 0;
            // Lv4→1, Lv5→1, Lv6→2, Lv7→2, Lv8+→3
            if (nextLevel >= 8) return 3;
            if (nextLevel >= 6) return 2;
            return 1;
        }

        /// <summary>Extra nav shards when upgrading a production line from <paramref name="currentTier"/> to next.</summary>
        public static int NavShardCostForLineUpgrade(int currentTier)
        {
            // T1→T2 costs 1; T2→T3 costs 2
            if (currentTier <= 0) return 0;
            if (currentTier == 1) return 1;
            if (currentTier == 2) return 2;
            return 0;
        }

        /// <summary>Map simulated hour index (1-based) to chapter 1–6.</summary>
        public static int ChapterForHour(int hour)
        {
            if (hour <= 1) return 1;
            if (hour <= 3) return 2;
            if (hour <= 6) return 3;
            if (hour <= 10) return 4;
            if (hour <= 14) return 5;
            return 6;
        }
    }
}
