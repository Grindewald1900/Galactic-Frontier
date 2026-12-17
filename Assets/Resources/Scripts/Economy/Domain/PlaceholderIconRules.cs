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
                // Legacy Resources/Images/Items names → distinct placeholders (no Steel.png share)
                "Steel" or "scrap" or "res_scrap" => "res_scrap",
                "Copper" => "res_alloy",
                "SteelBar" or "iron" or "res_iron" => "res_iron",
                "GoldBar" => "res_ingot",
                "Crystal" or "crystal" or "CrystalSand" or "res_crystal" => "res_crystal",
                "Organic" or "organic" or "res_organic" => "res_organic",
                "Wood" => "res_biofiber",
                "Water" => "res_ration",
                "Reactor" or "fac_reactor" => "fac_reactor",
                "Synth" or "fac_synth" => "fac_synth",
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
