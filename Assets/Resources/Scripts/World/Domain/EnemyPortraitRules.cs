namespace Assets.Resources.Scripts.World.Domain
{
    /// <summary>
    /// Maps enemy role (+ optional region/profile faction) to portrait sprite keys
    /// under <c>Images/Cards/Characters/</c>. Faction keys fall back to role art when missing.
    /// </summary>
    public static class EnemyPortraitRules
    {
        public const string Fallback = EnemyCatalog.PlaceholderSprite;

        public static string RoleKey(string role, bool boss = false)
        {
            if (boss) return "enemy_boss";
            if (string.IsNullOrEmpty(role)) return Fallback;
            return role.Trim().ToLowerInvariant() switch
            {
                "guard" or "tank" or "warrior" => "enemy_guard",
                "hunter" or "assassin" => "enemy_hunter",
                "raider" or "striker" => "enemy_raider",
                "support" or "caster" or "potioneer" => "enemy_support",
                _ => Fallback
            };
        }

        /// <summary>Faction bucket from region id, encounter id, or profile id.</summary>
        public static string FactionFromIds(string regionId, string encounterId, string profileId)
        {
            var hay = ((regionId ?? "") + " " + (encounterId ?? "") + " " + (profileId ?? "")).ToLowerInvariant();
            // Prefer explicit id tokens; avoid short substrings like "ore" matching "core".
            if (hay.Contains("mining")) return "mining";
            if (hay.Contains("convoy")) return "convoy";
            if (hay.Contains("rift") || hay.Contains("quantum")) return "rift";
            if (hay.Contains("abyss")) return "abyss";
            if (hay.Contains("frontier") || hay.Contains("anchor") || hay.Contains("mid_")) return "anchor";
            if (hay.Contains("outer") || hay.Contains("drone_sweeper")) return "outer";
            return "";
        }

        public static string PortraitKey(
            string role,
            bool boss = false,
            string regionId = null,
            string encounterId = null,
            string profileId = null)
        {
            var faction = FactionFromIds(regionId, encounterId, profileId);
            var roleKey = RoleKey(role, boss);
            if (string.IsNullOrEmpty(faction))
                return roleKey;

            if (boss || roleKey == "enemy_boss")
            {
                if (faction == "anchor") return "enemy_anchor_boss";
                return roleKey;
            }

            // Prefer faction × role plates generated in art-pass; else role fallback.
            var factionRole = (faction, roleKey) switch
            {
                ("outer", "enemy_guard") => "enemy_outer_guard",
                ("outer", "enemy_raider") => "enemy_outer_raider",
                ("mining", "enemy_guard") => "enemy_mining_guard",
                ("mining", "enemy_raider") => "enemy_mining_raider",
                ("convoy", "enemy_hunter") => "enemy_convoy_hunter",
                ("convoy", "enemy_raider") => "enemy_convoy_raider",
                ("rift", "enemy_raider") => "enemy_rift_raider",
                ("rift", "enemy_hunter") => "enemy_rift_hunter",
                ("abyss", "enemy_guard") => "enemy_abyss_guard",
                ("abyss", "enemy_raider") => "enemy_abyss_striker",
                ("anchor", "enemy_guard") => "enemy_anchor_guard",
                ("anchor", "enemy_raider") => "enemy_mid_signal",
                _ => null
            };

            if (faction == "anchor" && (profileId ?? "").Contains("mid_static"))
                return "enemy_mid_static";
            if (faction == "anchor" && (profileId ?? "").Contains("mid_overcharge"))
                return "enemy_mid_overcharge";
            if (faction == "anchor" && (profileId ?? "").Contains("mid_echo"))
                return "enemy_mid_echo";
            if (faction == "anchor" && (profileId ?? "").Contains("mid_signal"))
                return "enemy_mid_signal";
            if (faction == "anchor" && (profileId ?? "").Contains("mid_patrol"))
                return roleKey == "enemy_guard" ? "enemy_mid_patrol" : "enemy_mid_echo";

            return factionRole ?? roleKey;
        }
    }
}
