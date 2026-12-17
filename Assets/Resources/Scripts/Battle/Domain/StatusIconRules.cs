namespace Assets.Resources.Scripts.Battle.Domain
{
    /// <summary>
    /// DebuffType / BuffType are categories, not art keys.
    /// Icons must resolve from the specific damage, control, or attribute effect.
    /// </summary>
    public static class StatusIconRules
    {
        public const string QuestionKey = "Question";

        /// <summary>
        /// Returns the Resources status sprite key (file name without path).
        /// Pass enum.ToString() values; treat "None"/null/empty as absent.
        /// </summary>
        public static string ResolveDebuffKey(
            string damageType,
            string controllType,
            string attributeType,
            string name)
        {
            if (IsPresent(damageType))
                return damageType;
            if (IsPresent(controllType))
                return controllType;
            if (IsPresent(attributeType))
            {
                return attributeType switch
                {
                    "Attack" => "AttackDown",
                    "Defense" => "DefenseDown",
                    "Speed" => "Slowed",
                    _ => QuestionKey
                };
            }

            if (!string.IsNullOrWhiteSpace(name))
                return name.Trim();

            return QuestionKey;
        }

        public static string ResolveBuffKey(string attributeType, string name)
        {
            if (IsPresent(attributeType))
            {
                return attributeType switch
                {
                    "Attack" => "AttackUp",
                    "Defense" => "DefenseUp",
                    "Speed" => "SpeedUp",
                    _ => QuestionKey
                };
            }

            if (!string.IsNullOrWhiteSpace(name))
                return name.Trim();

            return QuestionKey;
        }

        /// <summary>
        /// True when a loaded sprite is the generic Default fallback and should be replaced.
        /// </summary>
        public static bool IsFallbackDefaultName(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName)) return true;
            return spriteName.Contains("Default");
        }

        private static bool IsPresent(string value) =>
            !string.IsNullOrWhiteSpace(value) && value != "None";
    }
}
