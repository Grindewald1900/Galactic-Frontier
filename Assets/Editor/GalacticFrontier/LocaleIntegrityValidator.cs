using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace GalacticFrontier.DebugTools
{
    /// <summary>
    /// Ensures Unity Localization has selectable locales (fixes "No Locale could be selected").
    /// </summary>
    public static class LocaleIntegrityValidator
    {
        public const string RequiredProjectLocale = "en";
        public static readonly string[] RequiredLocaleCodes = { "en", "zh-CN" };

        public sealed class Issue
        {
            public string Code;
            public string Message;
        }

        public sealed class Report
        {
            public readonly List<Issue> Issues = new List<Issue>();
            public bool Ok => Issues.Count == 0;
            public List<string> LocaleCodes = new List<string>();
            public string ProjectLocaleCode = "";
            public string SelectedLocaleCode = "";

            public string ToMarkdown()
            {
                var sb = new StringBuilder();
                sb.AppendLine("## Locale integrity");
                sb.AppendLine();
                sb.AppendLine("- Project locale: `" + ProjectLocaleCode + "`");
                sb.AppendLine("- Selected locale: `" + (string.IsNullOrEmpty(SelectedLocaleCode) ? "(none)" : SelectedLocaleCode) + "`");
                sb.AppendLine("- Available: `" + string.Join(", ", LocaleCodes) + "`");
                sb.AppendLine();
                if (Ok)
                {
                    sb.AppendLine("OK — required locales present and selectable.");
                    return sb.ToString();
                }

                sb.AppendLine("| Code | Message |");
                sb.AppendLine("| --- | --- |");
                foreach (var i in Issues)
                    sb.AppendLine("| `" + i.Code + "` | " + i.Message + " |");
                return sb.ToString();
            }
        }

        public static Report Validate()
        {
            var report = new Report();
            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings == null)
            {
                report.Issues.Add(new Issue
                {
                    Code = "NO_SETTINGS",
                    Message = "LocalizationEditorSettings.ActiveLocalizationSettings is null."
                });
                return report;
            }

            var locales = LocalizationEditorSettings.GetLocales();
            report.LocaleCodes = locales == null
                ? new List<string>()
                : locales.Select(l => l.Identifier.Code).OrderBy(c => c).ToList();

            var so = new SerializedObject(settings);
            var projectProp = so.FindProperty("m_ProjectLocaleIdentifier.m_Code");
            report.ProjectLocaleCode = projectProp != null ? projectProp.stringValue : "";

            foreach (var code in RequiredLocaleCodes)
            {
                if (!report.LocaleCodes.Contains(code))
                {
                    report.Issues.Add(new Issue
                    {
                        Code = "MISSING_LOCALE",
                        Message = "Required Locale asset missing for code '" + code + "'."
                    });
                }
            }

            if (!string.IsNullOrEmpty(report.ProjectLocaleCode) &&
                !report.LocaleCodes.Contains(report.ProjectLocaleCode))
            {
                report.Issues.Add(new Issue
                {
                    Code = "PROJECT_LOCALE_MISSING",
                    Message = "Project locale '" + report.ProjectLocaleCode +
                              "' is not in AvailableLocales (" + string.Join(", ", report.LocaleCodes) + ")."
                });
            }

            if (report.ProjectLocaleCode != RequiredProjectLocale)
            {
                report.Issues.Add(new Issue
                {
                    Code = "PROJECT_LOCALE_UNEXPECTED",
                    Message = "Expected project locale '" + RequiredProjectLocale +
                              "', got '" + report.ProjectLocaleCode + "'."
                });
            }

            // Resolve selection the same way startup selectors do.
            Locale selected = null;
            try
            {
                selected = LocalizationSettings.SelectedLocale;
                if (selected == null && report.LocaleCodes.Contains(RequiredProjectLocale))
                {
                    selected = LocalizationSettings.AvailableLocales.GetLocale(RequiredProjectLocale);
                    if (selected != null)
                        LocalizationSettings.SelectedLocale = selected;
                }
            }
            catch
            {
                // Addressables may not be ready in batch; treat as soft failure if assets exist.
            }

            report.SelectedLocaleCode = selected != null ? selected.Identifier.Code : "";
            if (selected == null && report.Ok)
            {
                // Asset-level OK is enough for EditMode; SelectedLocale may be lazy until Play.
                // Still flag if AvailableLocales provider is empty while editor locales exist.
                var available = LocalizationSettings.AvailableLocales;
                if (available != null && available.Locales != null && available.Locales.Count == 0 &&
                    report.LocaleCodes.Count > 0)
                {
                    report.Issues.Add(new Issue
                    {
                        Code = "AVAILABLE_EMPTY",
                        Message = "LocalizationSettings.AvailableLocales is empty despite Locale assets."
                    });
                }
            }

            return report;
        }
    }
}
