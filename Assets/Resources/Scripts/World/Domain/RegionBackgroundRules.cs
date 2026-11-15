namespace Assets.Resources.Scripts.World.Domain
{
    /// <summary>
    /// Region → starfield / battle backdrop keys under <c>Images/Placeholder/</c>
    /// (mirrored from Art/Placeholder Generated backgrounds).
    /// </summary>
    public static class RegionBackgroundRules
    {
        public const string ResourceFolder = "Images/Placeholder/";
        public const string DefaultKey = "bg_outer";

        public static string KeyForRegion(string regionId)
        {
            if (string.IsNullOrEmpty(regionId))
                return DefaultKey;
            if (regionId == WorldConstants.OuterBeltId) return "bg_outer";
            if (regionId == WorldConstants.MiningSpurId) return "bg_mining";
            if (regionId == WorldConstants.ConvoyLaneId) return "bg_convoy";
            if (regionId == WorldConstants.QuantumRiftId) return "bg_rift";
            if (regionId == WorldConstants.AbyssalEdgeId) return "bg_abyss";
            if (regionId == WorldConstants.FrontierBossId) return "bg_anchor";
            var lower = regionId.ToLowerInvariant();
            if (lower.Contains("mining")) return "bg_mining";
            if (lower.Contains("convoy")) return "bg_convoy";
            if (lower.Contains("rift")) return "bg_rift";
            if (lower.Contains("abyss")) return "bg_abyss";
            if (lower.Contains("frontier") || lower.Contains("anchor")) return "bg_anchor";
            return DefaultKey;
        }

        public static string ResourcePath(string regionId) =>
            ResourceFolder + KeyForRegion(regionId);

        public static string KeyForEncounter(string encounterId)
        {
            if (string.IsNullOrEmpty(encounterId))
                return DefaultKey;
            var lower = encounterId.ToLowerInvariant();
            if (lower.Contains("mining")) return "bg_mining";
            if (lower.Contains("convoy")) return "bg_convoy";
            if (lower.Contains("rift")) return "bg_rift";
            if (lower.Contains("abyss")) return "bg_abyss";
            if (lower.Contains("frontier") || lower.Contains("mid_")) return "bg_anchor";
            if (lower.Contains("outer") || lower.Contains("prologue")) return "bg_outer";
            return DefaultKey;
        }
    }
}
