using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Quest.Domain.Cond;

namespace Assets.Resources.Scripts.Quest.Domain
{
    /// <summary>Static domain → quest inverted index built from GF-Cond dirty-domain extraction (§2.5).</summary>
    public static class QuestDirtyIndex
    {
        public static Dictionary<string, List<string>> Build(QuestCatalogFileV2 catalog)
        {
            var map = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            if (catalog?.quests == null) return map;
            foreach (var quest in catalog.quests)
            {
                if (quest == null || string.IsNullOrEmpty(quest.id)) continue;
                if (quest.P1Status == QuestP1Status.Reserved) continue;
                var domains = new HashSet<string>(StringComparer.Ordinal);
                Collect(quest.trigger, domains);
                Collect(quest.goal, domains);
                foreach (var domain in domains)
                {
                    if (!map.TryGetValue(domain, out var list))
                    {
                        list = new List<string>();
                        map[domain] = list;
                    }
                    if (!list.Contains(quest.id)) list.Add(quest.id);
                }
            }
            return map;
        }

        private static void Collect(string expr, HashSet<string> domains)
        {
            try
            {
                var node = CondParser.Parse(expr ?? "");
                foreach (var d in CondValidator.CollectDirtyDomains(node))
                    if (!string.IsNullOrEmpty(d)) domains.Add(d);
            }
            catch
            {
                // Parse errors are reported by the catalog validator; skip here.
            }
        }
    }
}
