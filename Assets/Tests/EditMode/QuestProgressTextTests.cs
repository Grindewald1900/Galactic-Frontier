using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Assets.Resources.Scripts.Quest.Domain;
using Assets.Resources.Scripts.Quest.Domain.Cond;
using Assets.Resources.Scripts.Quest.Domain.Ui;

namespace GalacticFrontier.Tests.EditMode
{
    public sealed class QuestProgressTextTests
    {
        private static readonly Regex UnderscoredId = new Regex(@"\b[a-z]+(?:_[a-z0-9]+)+\b", RegexOptions.CultureInvariant);
        private static readonly Regex BareFn = new Regex(@"\b(?:count|craft|beacon|hasCharacter)\b", RegexOptions.CultureInvariant);
        private static readonly string[] RawPrefixes =
        {
            "flag.", "qc.", "item.", "region.", "deck.", "quest.", "ui."
        };

        [Test]
        public void RealCatalogHasExpectedEnabledQuestCount()
        {
            var file = QuestCatalogTestUtil.LoadCatalog();
            int enabled = 0;
            foreach (var quest in file.quests)
                if (quest != null && quest.P1Status != QuestP1Status.Reserved) enabled++;
            Assert.AreEqual(70, enabled);
        }

        [Test]
        public void UnknownLabelUsesFallbackWithoutRawKey()
        {
            var line = new QuestProgressLine { Label = "unknown.rawKey", IsBool = true, Done = false };
            string text = QuestProgressText.Format(line, id => id == "ui.quest_board.fallback" ? "Complete the objective" : id,
                _ => { });
            Assert.IsFalse(text.Contains("unknown.rawKey"));
            Assert.IsFalse(text.Contains("ui."));
            Assert.AreEqual("Complete the objective", text);
        }

        [Test]
        public void NumericLinesNeverExposeConditionPrefixes()
        {
            var line = new QuestProgressLine { Label = "item.count", Current = 1, Target = 4 };
            string text = QuestProgressText.Format(line, id => id == "ui.quest_board.item" ? "Hold {0} ({1}/{2})" : id,
                _ => { });
            Assert.IsFalse(text.Contains("item."));
            Assert.IsFalse(text.Contains("ui."));
        }

        [Test]
        public void EnabledCatalogProgressLinesNeverExposeRawKeysOrFallback()
        {
            var file = QuestCatalogTestUtil.LoadCatalog();
            var lookup = LoadUiStrings();
            QuestProgressDisplay.Wire(
                (en, zh) => string.IsNullOrEmpty(en) ? (zh ?? "") : en,
                id => Lookup(lookup, id));
            var world = new FakeQuestWorld();
            var state = new QuestStateV2();
            var ctx = new CondEvalContext { World = world, State = state };
            var failures = new List<string>();
            // Allowlist must stay empty — do not add entries to greenwash.
            var allowlist = new HashSet<string>(StringComparer.Ordinal);

            int enabled = 0;
            foreach (var quest in file.quests)
            {
                if (quest == null || quest.P1Status == QuestP1Status.Reserved) continue;
                enabled++;
                ctx.CurrentQuestId = quest.id ?? "";
                CondNode ast;
                try { ast = CondParser.Parse(quest.goal); }
                catch (Exception ex)
                {
                    failures.Add(quest.id + " parse: " + ex.Message);
                    continue;
                }

                IReadOnlyList<QuestProgressLine> lines;
                try { lines = CondEvaluator.Progress(ast, ctx); }
                catch (Exception ex)
                {
                    failures.Add(quest.id + " progress: " + ex.Message);
                    continue;
                }

                foreach (var line in lines)
                {
                    if (line == null) continue;
                    // Production formatter path: same lookup + display-name wiring the UI uses (text only).
                    string text = QuestProgressText.Format(
                        line,
                        id => Lookup(lookup, id),
                        QuestProgressDisplay.ResolveForUi,
                        _ => { });

                    if (allowlist.Contains(quest.id + "|" + (line.Label ?? "")))
                        continue;

                    if (string.IsNullOrEmpty(text) ||
                        text == "Complete the objective" ||
                        text == "完成目标")
                    {
                        failures.Add(quest.id + " fallback :: label=" + line.Label + " => " + text);
                        continue;
                    }

                    foreach (var prefix in RawPrefixes)
                    {
                        if (text.IndexOf(prefix, StringComparison.Ordinal) >= 0)
                        {
                            failures.Add(quest.id + " raw '" + prefix + "' :: label=" + line.Label + " => " + text);
                            break;
                        }
                    }

                    if (UnderscoredId.IsMatch(text))
                        failures.Add(quest.id + " underscored :: label=" + line.Label + " => " + text);
                    else if (BareFn.IsMatch(text))
                        failures.Add(quest.id + " bare-fn :: label=" + line.Label + " => " + text);
                }
            }

            Assert.AreEqual(70, enabled);
            Assert.AreEqual(0, allowlist.Count, "allowlist must be empty");
            Assert.AreEqual(0, failures.Count, failures.Count == 0 ? "" : string.Join(" | ", failures));
        }

        private static string Lookup(Dictionary<string, (string en, string zh)> table, string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            if (table != null && table.TryGetValue(id, out var entry) && !string.IsNullOrEmpty(entry.en))
                return entry.en;
            return id;
        }

        private static Dictionary<string, (string en, string zh)> LoadUiStrings()
        {
            string quests = QuestCatalogTestUtil.FindQuestsPath();
            string path = Path.Combine(Path.GetDirectoryName(quests) ?? "", "Localization", "UiStrings.json");
            if (!File.Exists(path))
                throw new FileNotFoundException("UiStrings.json not found next to Quests.json", path);
            var table = new Dictionary<string, (string en, string zh)>(StringComparer.Ordinal);
            var file = UnityEngine.JsonUtility.FromJson<UiStringsFile>(File.ReadAllText(path));
            if (file?.entries == null) return table;
            foreach (var e in file.entries)
            {
                if (e == null || string.IsNullOrEmpty(e.id)) continue;
                table[e.id] = (e.en ?? "", e.zh ?? "");
            }
            return table;
        }

        [Serializable]
        private class UiStringsFile
        {
            public List<UiStringEntry> entries = new List<UiStringEntry>();
        }

        [Serializable]
        private class UiStringEntry
        {
            public string id;
            public string en;
            public string zh;
        }
    }
}
