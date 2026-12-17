namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Maps player card archetypes to vertical card-art plates (attack / defense / skill / tech).
    /// Sprites live under <c>Images/Cards/Art/</c> (mirrored from Art/Placeholder).
    /// String-based so EditMode tests can lock the mapping without Cards assembly refs.
    /// </summary>
    public static class CardArtRules
    {
        public const string ResourceFolder = "Images/Cards/Art/";

        public static string KeyForArchetypeName(string archetypeName)
        {
            if (string.IsNullOrEmpty(archetypeName))
                return "card_defense";
            switch (archetypeName.Trim())
            {
                case "Warrior":
                case "Assassin":
                case "Monster":
                    return "card_attack";
                case "Magician":
                case "Potioneer":
                    return "card_skill";
                case "Mechanician":
                    return "card_tech";
                default:
                    return "card_defense";
            }
        }

        public static string RoleLabelForArchetypeName(string archetypeName) =>
            KeyForArchetypeName(archetypeName) switch
            {
                "card_attack" => "attack",
                "card_skill" => "skill",
                "card_tech" => "tech",
                _ => "defense"
            };
    }
}
