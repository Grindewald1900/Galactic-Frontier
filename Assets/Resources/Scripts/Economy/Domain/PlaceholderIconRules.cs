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
                "Steel" or "Copper" or "res_scrap" or "scrap" => "res_scrap",
                "SteelBar" or "GoldBar" or "res_iron" or "iron" => "res_iron",
                "Crystal" or "res_crystal" or "crystal" => "res_crystal",
                "Organic" or "Wood" or "Water" or "res_organic" or "organic" => "res_organic",
                "res_energy" or "energy" or "CrystalSand" => "res_energy",
                "res_credits" or "credits" or "credit" => "res_credits",
                "res_repair" or "repair" => "res_repair",
                "res_alloy" or "alloy" => "res_alloy",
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
