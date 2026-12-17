using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Quest.Domain;

namespace Assets.Resources.Scripts.Quest
{
    /// <summary>Event bus + dirty-domain inverted index (§2.5). Tick drains pending via <see cref="QuestServiceV2"/>.</summary>
    public static class QuestEvents
    {
        private static Dictionary<string, List<string>> index =
            new Dictionary<string, List<string>>(StringComparer.Ordinal);
        private static readonly HashSet<string> pendingQuests = new HashSet<string>(StringComparer.Ordinal);
        private static bool fullRefreshPending;

        /// <summary>Raised when any domain is marked dirty (optional observers).</summary>
        public static event Action<string> DomainDirtied;

        public static void RebuildIndex(QuestCatalogFileV2 catalog)
        {
            index = QuestDirtyIndex.Build(catalog) ?? new Dictionary<string, List<string>>(StringComparer.Ordinal);
            pendingQuests.Clear();
            fullRefreshPending = false;
        }

        public static void MarkDirty(string domain)
        {
            if (string.IsNullOrEmpty(domain)) return;
            DomainDirtied?.Invoke(domain);
            if (index != null && index.TryGetValue(domain, out var quests) && quests != null)
            {
                for (int i = 0; i < quests.Count; i++)
                {
                    var id = quests[i];
                    if (!string.IsNullOrEmpty(id))
                        pendingQuests.Add(id);
                }
            }
            else
            {
                // Unknown domain or empty index → full refresh next Tick.
                fullRefreshPending = true;
            }
        }

        public static void MarkAllDirty()
        {
            fullRefreshPending = true;
        }

        public static bool HasPending => fullRefreshPending || pendingQuests.Count > 0;

        /// <summary>Drain pending quest ids. Returns null when a full refresh is required.</summary>
        public static List<string> DrainPendingOrNullForFull()
        {
            if (fullRefreshPending)
            {
                fullRefreshPending = false;
                pendingQuests.Clear();
                return null;
            }

            if (pendingQuests.Count == 0)
                return new List<string>();

            var list = new List<string>(pendingQuests);
            pendingQuests.Clear();
            return list;
        }
    }
}
