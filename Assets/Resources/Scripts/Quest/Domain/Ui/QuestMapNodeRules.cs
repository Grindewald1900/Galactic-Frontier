namespace Assets.Resources.Scripts.Quest.Domain.Ui
{
    /// <summary>Map-node generation rule: an explicit tracked quest pin keeps its valid target node renderable.</summary>
    public static class QuestMapNodeRules
    {
        public static bool ShouldGenerateNode(string bodyId, bool isOnMap, bool hasTrackedQuest) =>
            !string.IsNullOrEmpty(bodyId) && (isOnMap || hasTrackedQuest);
    }
}
