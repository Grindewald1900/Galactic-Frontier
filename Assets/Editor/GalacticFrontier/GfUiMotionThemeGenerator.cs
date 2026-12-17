using Assets.Resources.Scripts.UI.Nexus;
using UnityEditor;
using UnityEngine;

namespace GalacticFrontier.EditorTools
{
    public static class GfUiMotionThemeGenerator
    {
        const string AssetPath = "Assets/Resources/Ui/GfUiMotionTheme.asset";

        [MenuItem("Galactic Frontier/UI/Ensure Motion Theme Asset")]
        public static void EnsureAsset()
        {
            Ensure();
        }

        public static GfUiMotionTheme Ensure()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GfUiMotionTheme>(AssetPath);
            if (existing != null)
            {
                existing.ResetToDefaults();
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                return existing;
            }

            if (!AssetDatabase.IsValidFolder("Assets/Resources/Ui"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                    AssetDatabase.CreateFolder("Assets", "Resources");
                AssetDatabase.CreateFolder("Assets/Resources", "Ui");
            }

            var theme = ScriptableObject.CreateInstance<GfUiMotionTheme>();
            theme.ResetToDefaults();
            AssetDatabase.CreateAsset(theme, AssetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return theme;
        }
    }
}
