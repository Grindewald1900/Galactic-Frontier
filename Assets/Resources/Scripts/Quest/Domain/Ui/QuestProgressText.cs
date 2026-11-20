using System;
using System.Collections.Generic;
using System.Globalization;

namespace Assets.Resources.Scripts.Quest.Domain.Ui
{
    public static class QuestProgressText
    {
        private static readonly HashSet<string> Missing = new HashSet<string>(StringComparer.Ordinal);

        public static string Format(QuestProgressLine line, Func<string, string> lookup, Action<string> warn)
        {
            if (line == null) return Resolve("ui.quest_board.fallback", lookup);
            string raw = line.Label ?? "";
            string key = KeyFor(raw);
            string template = lookup == null ? "" : lookup(key);
            if (string.IsNullOrEmpty(template) || template == key)
            {
                if (Missing.Add(key)) warn?.Invoke("[QUEST_UI] Missing quest progress string: " + key);
                template = Resolve("ui.quest_board.fallback", lookup);
            }
            string subject = Humanize(raw);
            if (line.IsBool) return string.Format(CultureInfo.InvariantCulture, template, subject);
            return string.Format(CultureInfo.InvariantCulture, template, subject,
                line.Current.ToString("0", CultureInfo.InvariantCulture),
                line.Target.ToString("0", CultureInfo.InvariantCulture));
        }

        private static string Resolve(string id, Func<string, string> lookup)
        {
            if (lookup == null) return "Complete the objective";
            string value = lookup(id);
            return value == id ? "Complete the objective" : value;
        }

        private static string KeyFor(string raw)
        {
            if (raw.StartsWith("flag.", StringComparison.Ordinal)) return "ui.quest_board." + raw;
            int dot = raw.IndexOf('.');
            string kind = dot > 0 ? raw.Substring(0, dot) : raw;
            switch (kind)
            {
                case "qc": case "item": case "region": case "deck": case "quest": case "ship":
                case "player": case "idle": case "feature": case "line": case "body": case "credits":
                    return "ui.quest_board." + kind;
                default: return "ui.quest_board.fallback";
            }
        }

        private static string Humanize(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "objective";
            int dot = raw.IndexOf('.');
            string value = dot >= 0 ? raw.Substring(dot + 1) : raw;
            return value.Replace("_", " ").Replace(".", " ");
        }
    }
}
