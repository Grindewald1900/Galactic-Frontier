namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Tier badge (card top-left). Only TierA–E have hand-made coin art under Images/Badges/;
    /// TierS / TierSS get a code-drawn coin in the same style instead of the blank default sprite.
    /// </summary>
    public static class CardBadgeRules
    {
        static readonly string[] ArtTiers = { "TierA", "TierB", "TierC", "TierD", "TierE" };

        public static bool HasBadgeArt(string tierName)
        {
            if (string.IsNullOrEmpty(tierName))
                return false;
            foreach (var t in ArtTiers)
            {
                if (t == tierName)
                    return true;
            }
            return false;
        }

        /// <summary>Letter on the coin: TierS → "S", TierSS → "SS", None/empty → "".</summary>
        public static string Letter(string tierName)
        {
            if (string.IsNullOrEmpty(tierName) || tierName == "None")
                return "";
            return tierName.StartsWith("Tier") ? tierName.Substring(4) : tierName;
        }

        /// <summary>Coin colours (RGB 0–1) for the drawn fallback: rim, face, letter.</summary>
        public static void FallbackColors(string tierName,
            out float rimR, out float rimG, out float rimB,
            out float faceR, out float faceG, out float faceB)
        {
            if (tierName == "TierSS")
            {
                rimR = 1f; rimG = 0.62f; rimB = 0.86f;
                faceR = 0.86f; faceG = 0.22f; faceB = 0.6f;
                return;
            }
            // TierS (and anything else without art): warm orange-red, above A's gold.
            rimR = 1f; rimG = 0.72f; rimB = 0.45f;
            faceR = 0.9f; faceG = 0.36f; faceB = 0.12f;
        }
    }
}
