using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Reports catalog items that share the same icon key (after canonical mapping).
    /// Intentional shares can be listed in <see cref="AllowedSharedIcons"/>.
    /// </summary>
    public static class ItemIconShareRules
    {
        /// <summary>Icons that may be shared across multiple defs (empty = unique required).</summary>
        public static readonly HashSet<string> AllowedSharedIcons = new HashSet<string>
        {
            // Equipment and blueprint family icons are intentionally shared by every item of that family
            // (doc 31 s5.3; keys from Tools/gf-icons/items.json).
            "eq_rifle", "eq_blade", "eq_staff", "eq_injector", "eq_hammer", "eq_arm", "eq_armor", "eq_accessory", "eq_tool",
            "bp_rifle", "bp_blade", "bp_staff", "bp_injector", "bp_hammer", "bp_arm", "bp_armor", "bp_accessory", "bp_tool",
            // Blueprint fragments currently use one family placeholder until dedicated art exists.
            "bpf_placeholder",
        };

        public sealed class ShareGroup
        {
            public string IconKey;
            public List<string> ItemIds = new List<string>();
        }

        public sealed class Report
        {
            public readonly List<ShareGroup> Shared = new List<ShareGroup>();
            public readonly List<string> MissingPlaceholderKeys = new List<string>();
            public int ItemCount;
            public int UniqueIconCount;
            public bool Ok => Shared.Count == 0;

            public string ToMarkdown()
            {
                var sb = new StringBuilder();
                sb.AppendLine("## Item icon share");
                sb.AppendLine();
                sb.AppendLine("- Items: " + ItemCount);
                sb.AppendLine("- Unique icons: " + UniqueIconCount);
                sb.AppendLine("- Shared groups: " + Shared.Count);
                sb.AppendLine();
                if (Ok)
                {
                    sb.AppendLine("OK — no unexpected shared icons.");
                    return sb.ToString();
                }

                sb.AppendLine("| Icon | Items |");
                sb.AppendLine("| --- | --- |");
                foreach (var g in Shared)
                    sb.AppendLine("| `" + g.IconKey + "` | " + string.Join(", ", g.ItemIds.Select(id => "`" + id + "`")) + " |");
                return sb.ToString();
            }
        }

        public static Report Analyze(IReadOnlyDictionary<string, ItemDef> catalog = null)
        {
            catalog ??= ItemCatalog.All;
            var report = new Report { ItemCount = catalog.Count };
            var byIcon = new Dictionary<string, List<string>>();
            foreach (var kv in catalog)
            {
                var def = kv.Value;
                if (def == null) continue;
                var key = PlaceholderIconRules.CanonicalResourceKey(def.icon);
                if (!byIcon.TryGetValue(key, out var list))
                {
                    list = new List<string>();
                    byIcon[key] = list;
                }

                list.Add(def.itemDefId);
            }

            report.UniqueIconCount = byIcon.Count;
            foreach (var kv in byIcon.OrderBy(k => k.Key))
            {
                if (kv.Value.Count <= 1) continue;
                if (AllowedSharedIcons.Contains(kv.Key)) continue;
                report.Shared.Add(new ShareGroup
                {
                    IconKey = kv.Key,
                    ItemIds = kv.Value.OrderBy(id => id).ToList()
                });
            }

            return report;
        }
    }
}
