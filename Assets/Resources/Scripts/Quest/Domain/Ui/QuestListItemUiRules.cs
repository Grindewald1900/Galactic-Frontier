using System.Collections.Generic;

namespace Assets.Resources.Scripts.Quest.Domain
{
    /// <summary>Pure expand/collapse rules for Bridge / Missions quest list rows.</summary>
    public static class QuestListItemUiRules
    {
        /// <summary>
        /// Toggles <paramref name="questId"/> in <paramref name="expandedIds"/>.
        /// Returns true when the id is expanded after the call.
        /// </summary>
        public static bool ToggleExpanded(ISet<string> expandedIds, string questId)
        {
            if (expandedIds == null || string.IsNullOrEmpty(questId))
                return false;
            if (expandedIds.Contains(questId))
            {
                expandedIds.Remove(questId);
                return false;
            }

            expandedIds.Add(questId);
            return true;
        }

        public static bool IsExpanded(ISet<string> expandedIds, string questId) =>
            expandedIds != null && !string.IsNullOrEmpty(questId) && expandedIds.Contains(questId);

        public static float ExpandChevronZDegrees(bool expanded) => expanded ? 90f : -90f;
    }
}
