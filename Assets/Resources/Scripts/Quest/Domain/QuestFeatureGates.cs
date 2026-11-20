namespace Assets.Resources.Scripts.Quest.Domain
{
    /// <summary>P1 feature gates. Reserved gates such as poi_investigate and faction_affinity stay off.</summary>
    public static class QuestFeatureGates
    {
        public static bool IsOn(string gate) => false;
    }
}
