using System;
using System.Collections.Generic;
using System.Globalization;

namespace Assets.Resources.Scripts.Quest.Domain.Ui
{
    public static class QuestProgressText
    {
        private static readonly HashSet<string> MissingKeys = new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> MissingNames = new HashSet<string>(StringComparer.Ordinal);

        public static string Format(QuestProgressLine line, Func<string, string> lookup, Action<string> warn)
        {
            return Format(line, lookup, null, warn);
        }

        public static string Format(QuestProgressLine line, Func<string, string> lookup,
            Func<string, string, string> displayName, Action<string> warn)
        {
            if (line == null) return Resolve("ui.quest_board.fallback", lookup);
            string raw = line.Label ?? "";
            string template = LookupTemplate(raw, lookup, warn);
            string subject = Humanize(raw, displayName, warn);
            if (subject == null)
                return Resolve("ui.quest_board.fallback", lookup);

            string current = line.Current.ToString("0", CultureInfo.InvariantCulture);
            string target = line.Target.ToString("0", CultureInfo.InvariantCulture);
            try
            {
                return string.Format(CultureInfo.InvariantCulture, template, subject, current, target);
            }
            catch (FormatException)
            {
                return Resolve("ui.quest_board.fallback", lookup);
            }
        }

        private static string LookupTemplate(string raw, Func<string, string> lookup, Action<string> warn)
        {
            string pathKey = PathKey(raw);
            string template = lookup == null ? "" : lookup(pathKey);
            if (!string.IsNullOrEmpty(template) && template != pathKey)
                return template;

            string kindKey = KindKey(raw);
            if (!string.Equals(kindKey, pathKey, StringComparison.Ordinal))
            {
                template = lookup == null ? "" : lookup(kindKey);
                if (!string.IsNullOrEmpty(template) && template != kindKey)
                    return template;
            }

            if (MissingKeys.Add(pathKey))
                warn?.Invoke("[QUEST_UI] Missing quest progress string: " + pathKey);
            return Resolve("ui.quest_board.fallback", lookup);
        }

        private static string Resolve(string id, Func<string, string> lookup)
        {
            if (lookup == null) return "Complete the objective";
            string value = lookup(id);
            return value == id || string.IsNullOrEmpty(value) ? "Complete the objective" : value;
        }

        private static string PathKey(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "ui.quest_board.fallback";
            if (raw.StartsWith("flag.", StringComparison.Ordinal))
                return "ui.quest_board." + raw;
            if (raw.StartsWith("countTrue", StringComparison.Ordinal))
                return "ui.quest_board.countTrue";
            string path = raw;
            int paren = raw.IndexOf('(');
            if (paren > 0) path = raw.Substring(0, paren);
            return "ui.quest_board." + path;
        }

        private static string KindKey(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "ui.quest_board.fallback";
            if (raw.StartsWith("flag.", StringComparison.Ordinal))
                return "ui.quest_board." + raw;
            if (raw.StartsWith("countTrue", StringComparison.Ordinal))
                return "ui.quest_board.countTrue";
            int dot = raw.IndexOf('.');
            string kind = dot > 0 ? raw.Substring(0, dot) : raw;
            int paren = kind.IndexOf('(');
            if (paren > 0) kind = kind.Substring(0, paren);
            switch (kind)
            {
                case "stat": return "ui.quest_board.qc";
                case "card": return "ui.quest_board.deck";
                case "qc": case "item": case "region": case "deck": case "quest": case "ship":
                case "player": case "idle": case "feature": case "line": case "body": case "credits":
                case "poi": case "bodies": case "explore": case "lanes": case "chart": case "faction":
                    return "ui.quest_board." + kind;
                default: return "ui.quest_board.fallback";
            }
        }

        private static string Humanize(string raw, Func<string, string, string> displayName, Action<string> warn)
        {
            if (string.IsNullOrEmpty(raw)) return "objective";
            if (raw.StartsWith("flag.", StringComparison.Ordinal))
                return "";
            if (raw.StartsWith("countTrue", StringComparison.Ordinal))
                return "";

            int dot = raw.IndexOf('.');
            string kind = dot >= 0 ? raw.Substring(0, dot) : "";
            string value = dot >= 0 ? raw.Substring(dot + 1) : raw;
            int paren = value.IndexOf('(');
            if (paren < 0)
            {
                // Identifier path — subject unused when template is a full sentence.
                return value.Replace("_", " ").Replace(".", " ");
            }

            string fn = value.Substring(0, paren);
            string args = value.Substring(paren + 1).TrimEnd(')');
            string id = args.Trim().Trim('\'', '"');
            if (string.IsNullOrEmpty(id))
                return "";

            string named = displayName == null ? "" : displayName(kind, id);
            if (!string.IsNullOrEmpty(named))
                return named;

            string missKey = kind + ":" + id;
            if (MissingNames.Add(missKey))
                warn?.Invoke("[QUEST_UI] Missing quest progress display name: " + missKey);
            // Do not show raw ids or underscore-humanized strings — caller falls back.
            return null;
        }
    }
}
