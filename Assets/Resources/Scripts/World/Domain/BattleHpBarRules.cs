using System;

namespace Assets.Resources.Scripts.World.Domain
{
    /// <summary>
    /// Card HP bar look in battle. Allies and normal enemies share one HP colour (green); side identity comes
    /// from nameplates / board halves / frames, not bar colour. The boss card gets its own bar: crimson fill on
    /// a dark crimson track, gold frame, a taller bar with segment ticks, and a gold diamond marker. Energy bars
    /// are unchanged (cyan).
    /// </summary>
    public static class BattleHpBarRules
    {
        /// <summary>Shared HP fill (NexusTheme.Green).</summary>
        public const string HpFillHex = "#34D399";
        public const string BossFillHex = "#E11D48";
        public const string BossTrackHex = "#2A0A14";
        /// <summary>NexusTheme.Gold.</summary>
        public const string BossFrameHex = "#E8A832";
        public const string BossTickHex = "#05070F";
        public const float BossTickAlpha = 0.6f;

        /// <summary>Boss bar height (card units); the shared bar is CardReadabilityRules.HealthBarHeight (16).</summary>
        public const float BossBarHeight = 20f;
        public const float BossFrameThickness = 2f;
        public const float BossTickWidth = 1.5f;
        public const float BossMarkerSize = 11f;
        /// <summary>Segments on the boss bar (ticks at 25 / 50 / 75%).</summary>
        public const int BossSegments = 4;

        public static string FillHex(bool isBossCard) => isBossCard ? BossFillHex : HpFillHex;

        /// <summary>Bottom side-total bar: same HP green both sides; the enemy total turns boss crimson in boss fights.</summary>
        public static string TeamBarHex(bool enemySide, bool bossEncounter) =>
            enemySide && bossEncounter ? BossFillHex : HpFillHex;

        /// <summary>Tick positions along the bar (0..1), excluding both ends.</summary>
        public static float[] TickFractions(int segments = BossSegments)
        {
            int n = Math.Max(1, segments);
            var ticks = new float[n - 1];
            for (int i = 1; i < n; i++)
                ticks[i - 1] = (float)i / n;
            return ticks;
        }

        /// <summary>Encounter slot index from a battle card id ("profile@encounter#i"); -1 when absent.</summary>
        public static int SlotIndexFromCardId(string cardId)
        {
            if (string.IsNullOrEmpty(cardId))
                return -1;
            int hash = cardId.LastIndexOf('#');
            if (hash < 0 || hash == cardId.Length - 1)
                return -1;
            return int.TryParse(cardId.Substring(hash + 1), out int i) ? i : -1;
        }

        static bool IsPhasedBoss(string profileId)
        {
            var profile = EnemyCatalog.Get(profileId);
            return profile?.phases != null && profile.phases.Length > 0;
        }

        /// <summary>
        /// Is this battle card the boss? Never an ally. A boss profile (EnemyCatalog boss with phases) is the boss
        /// anywhere. Otherwise, in a boss encounter (<see cref="BattleBackdropRules.IsBossEncounter"/>) without a
        /// boss profile, the lead slot (highest level, first on ties) is the boss.
        /// </summary>
        public static bool IsBossCard(bool isPlayerCard, EncounterConfig encounter, string profileId, int slotIndex)
        {
            if (isPlayerCard)
                return false;
            if (IsPhasedBoss(profileId))
                return true;
            if (!BattleBackdropRules.IsBossEncounter(encounter) || encounter.enemies == null)
                return false;
            int lead = -1, leadLevel = int.MinValue;
            for (int i = 0; i < encounter.enemies.Length; i++)
            {
                var slot = encounter.enemies[i];
                if (EnemyCatalog.IsEmptySlot(slot))
                    continue;
                if (!string.IsNullOrEmpty(slot.profileId) && IsPhasedBoss(slot.profileId))
                    return false;
                if (slot.level > leadLevel)
                {
                    lead = i;
                    leadLevel = slot.level;
                }
            }
            return lead >= 0 && slotIndex == lead;
        }
    }
}
