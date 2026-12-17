namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Enemy card art layering, same scheme as player cards:
    /// base layer = Tier*_Default background by the enemy's tier, top layer = transparent portrait
    /// <c>&lt;portraitKey&gt;_01</c> (Images/Cards/Characters). Enemies that only have the old opaque
    /// plate <c>&lt;portraitKey&gt;</c> keep the baked path (plate on both layers, no badge).
    /// Engine-free so EditMode tests can lock the decision.
    /// </summary>
    public static class EnemyCardArtRules
    {
        /// <summary>Suffix of the transparent portrait (matches hero <c>&lt;Name&gt;_01</c>).</summary>
        public const string TransparentSuffix = "_01";

        /// <summary>Resources folder of dedicated 256x256 head-and-shoulders sprites (same file name as the portrait).</summary>
        public const string BustFolder = "Images/Cards/Busts/";

        public const string DefaultTierName = "TierC";

        public enum Layering
        {
            /// <summary>Tier background + transparent portrait + tier badge (player-card scheme).</summary>
            TierBackgroundWithPortrait,
            /// <summary>Legacy opaque plate on both layers, badge hidden.</summary>
            BakedPlate,
            /// <summary>No art: default sprite on both layers.</summary>
            None
        }

        public static string TransparentKey(string portraitKey) =>
            string.IsNullOrEmpty(portraitKey) ? "" : portraitKey + TransparentSuffix;

        public static Layering Choose(bool hasTransparent, bool hasBaked) =>
            hasTransparent ? Layering.TierBackgroundWithPortrait
            : hasBaked ? Layering.BakedPlate
            : Layering.None;

        /// <summary>True when the portrait sits on its own layer (Tier background underneath).</summary>
        public static bool ShowsTierBackground(Layering layering) => layering == Layering.TierBackgroundWithPortrait;

        /// <summary>Tier badge only makes sense when the Tier background is visible.</summary>
        public static bool ShowsBadge(Layering layering) => layering == Layering.TierBackgroundWithPortrait;

        /// <summary>Background sprite name under Images/Cards/Background for a tier name (TierS..TierE).</summary>
        public static string TierBackgroundKey(string tierName) =>
            (string.IsNullOrEmpty(tierName) || tierName == "None" ? DefaultTierName : tierName) + "_Default";

        /// <summary>Enemy card tier by stage: boss = TierA, elite = TierB, normal = TierC.</summary>
        public static string TierNameForStage(bool boss, bool elite) =>
            boss ? "TierA" : elite ? "TierB" : DefaultTierName;
    }
}
