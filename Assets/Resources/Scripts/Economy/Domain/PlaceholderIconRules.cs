namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>Pure icon-key mapping for placeholder art (no Unity dependencies).</summary>
    public static class PlaceholderIconRules
    {
        public const int StandardSize = 64;

        public static string CanonicalResourceKey(string icon)
        {
            if (string.IsNullOrEmpty(icon))
                return "item_generic";

            return icon switch
            {
                // Legacy Resources/Images/Items names → placeholders
                "Steel" or "Copper" or "scrap" or "res_scrap" => "res_scrap",
                "SteelBar" or "GoldBar" or "iron" or "res_iron" => "res_iron",
                "Crystal" or "crystal" or "CrystalSand" or "res_crystal" => "res_crystal",
                "Organic" or "Wood" or "Water" or "organic" or "res_organic" => "res_organic",
                "energy" or "res_energy" => "res_energy",
                "credits" or "credit" or "res_credits" => "res_credits",
                "repair" or "res_repair" => "res_repair",
                "alloy" or "res_alloy" => "res_alloy",
                // Pass through already-canonical keys (res_*, eq_*, fac_*, item_*)
                _ => icon
            };
        }

        public static string TierBadgeKey(string tier)
        {
            if (string.IsNullOrEmpty(tier))
                return "tier_E";
            return "tier_" + tier.Trim().ToUpperInvariant();
        }

        public static string QuestTypeKey(string questType) => questType switch
        {
            "Story" => "quest_story",
            "Onboarding" => "quest_onboarding",
            "Expedition" => "quest_expedition",
            "Ship" => "quest_ship",
            "Loop" => "quest_loop",
            _ => "quest_story"
        };
    }
}
