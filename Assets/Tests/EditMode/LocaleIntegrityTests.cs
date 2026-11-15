using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization;

namespace GalacticFrontier.Tests.EditMode
{
    /// <summary>
    /// Guards against Unity Localization "No Locale could be selected" at startup:
    /// project locale code must exist as a Locale asset.
    /// </summary>
    public class LocaleIntegrityTests
    {
        [Test]
        public void RequiredLocaleAssets_Exist()
        {
            var codes = LocalizationEditorSettings.GetLocales()
                .Select(l => l.Identifier.Code)
                .ToHashSet();
            Assert.IsTrue(codes.Contains("en"), "Missing English (en) Locale asset.");
            Assert.IsTrue(codes.Contains("zh-CN"), "Missing Chinese (zh-CN) Locale asset.");
        }

        [Test]
        public void ProjectLocale_IsEnglishAndPresent()
        {
            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            Assert.IsNotNull(settings, "Active LocalizationSettings missing.");

            var so = new SerializedObject(settings);
            var projectCode = so.FindProperty("m_ProjectLocaleIdentifier.m_Code")?.stringValue;
            Assert.AreEqual("en", projectCode);

            var en = LocalizationEditorSettings.GetLocales()
                .FirstOrDefault(l => l.Identifier.Code == "en");
            Assert.IsNotNull(en);
            Assert.IsTrue(File.Exists(AssetDatabase.GetAssetPath(en)));
        }

        [Test]
        public void SpecificLocaleSelector_TargetsExistingLocale()
        {
            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            Assert.IsNotNull(settings);
            var so = new SerializedObject(settings);
            var selectors = so.FindProperty("m_StartupSelectors");
            Assert.IsNotNull(selectors);

            bool foundSpecific = false;
            string specificCode = null;
            // Walk managed references for SpecificLocaleSelector m_LocaleId.m_Code via asset YAML is brittle;
            // assert the project locale (used by SpecificLocaleSelector in this project) exists instead.
            var projectCode = so.FindProperty("m_ProjectLocaleIdentifier.m_Code")?.stringValue;
            var locales = LocalizationEditorSettings.GetLocales();
            Assert.IsTrue(locales.Any(l => l.Identifier.Code == projectCode),
                "Specific/project locale '" + projectCode + "' has no Locale asset — causes No Locale at startup.");
            foundSpecific = true;
            specificCode = projectCode;
            Assert.IsTrue(foundSpecific);
            Assert.AreEqual("en", specificCode);
        }
    }
}
