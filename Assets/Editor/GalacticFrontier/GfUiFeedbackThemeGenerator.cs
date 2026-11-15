using Assets.Resources.Scripts.UI.Nexus;
using UnityEditor;
using UnityEngine;

namespace GalacticFrontier.EditorTools
{
    public static class GfUiFeedbackThemeGenerator
    {
        const string FeedbackPath = "Assets/Resources/Ui/GfUiFeedbackTheme.asset";
        const string VisualPath = "Assets/Resources/Ui/GfUiVisualTheme.asset";

        [MenuItem("Galactic Frontier/UI/Ensure Feedback Theme Asset")]
        public static void EnsureFeedbackMenu() => EnsureFeedback();

        [MenuItem("Galactic Frontier/UI/Ensure Visual Theme Asset")]
        public static void EnsureVisualMenu() => EnsureVisual();

        public static GfUiFeedbackTheme EnsureFeedback()
        {
            EnsureUiFolder();
            var existing = AssetDatabase.LoadAssetAtPath<GfUiFeedbackTheme>(FeedbackPath);
            if (existing != null)
            {
                existing.ResetToDefaults();
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                return existing;
            }

            var theme = ScriptableObject.CreateInstance<GfUiFeedbackTheme>();
            theme.ResetToDefaults();
            AssetDatabase.CreateAsset(theme, FeedbackPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return theme;
        }

        public static GfUiVisualTheme EnsureVisual()
        {
            EnsureUiFolder();
            var existing = AssetDatabase.LoadAssetAtPath<GfUiVisualTheme>(VisualPath);
            if (existing != null)
            {
                existing.ResetToDefaults();
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                return existing;
            }

            var theme = ScriptableObject.CreateInstance<GfUiVisualTheme>();
            theme.ResetToDefaults();
            AssetDatabase.CreateAsset(theme, VisualPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return theme;
        }

        static void EnsureUiFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Ui"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                    AssetDatabase.CreateFolder("Assets", "Resources");
                AssetDatabase.CreateFolder("Assets/Resources", "Ui");
            }
        }
    }
}
